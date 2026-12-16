import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type CSSProperties,
  type FormEvent,
  type PointerEvent as ReactPointerEvent,
} from "react";
import { useLocation, useNavigate } from "react-router-dom";
import {
  ArrowRight,
  History,
  Info,
  Keyboard,
  Loader2,
  Send,
  Trash2,
  X,
} from "lucide-react";
import { LiquidVoiceOrb, type LiquidOrbState } from "./LiquidVoiceOrb";
import { api } from "../../lib/apiClient";
import { extractApiError } from "../../lib/format";
import type { ApiResponse, Note, Transaction, Wallet } from "../../lib/types";
import { clearVoiceEvidence, getVoiceEvidence, saveVoiceEvidence } from "./evidenceStorage";
import type {
  AiDraftHandoffState,
  VoiceDraftIntent,
  VoiceDraftResponse,
  VoiceDraftTargetItem,
  VoiceDraftTodoItem,
  VoiceDraftTransactionItem,
  VoiceEvidenceRecord,
} from "./types";
import { useVoiceRecognition } from "./useVoiceRecognition";

type Props = {
  currentUserKey?: string;
};

type BubbleMode = "closed" | "listening" | "analyzing" | "evidence" | "manual" | "history";

const NOTE_TARGET_REQUIRED_INTENTS: VoiceDraftIntent[] = [
  "update_note",
  "share_note",
  "add_comment",
  "update_todo",
];

const WALLET_TARGET_REQUIRED_INTENTS: VoiceDraftIntent[] = [
  "update_wallet",
  "share_wallet",
  "create_transaction",
  "update_transaction",
  "create_transfer",
  "view_wallet_report",
];

const STRICT_LOOKUP_INTENTS: VoiceDraftIntent[] = [
  "open_note",
  "open_wallet",
  "open_todo",
  "find_transaction",
  "restore_note",
  "pin_note",
  "navigate",
];

const POS_STORAGE_KEY = "sharednote_ai_orb_pos_v1";
const DRAG_MARGIN = 12;

type OrbPos = { x: number; y: number };

function getViewportSize() {
  if (typeof window === "undefined") return { width: 1280, height: 800 };
  return { width: window.innerWidth, height: window.innerHeight };
}

function getOrbDimension(active: boolean, viewportWidth: number) {
  if (viewportWidth <= 768) return active ? 92 : 76;
  return active ? 106 : 86;
}

function clampOrbPos(pos: OrbPos, size: number, vw: number, vh: number): OrbPos {
  return {
    x: Math.round(Math.max(DRAG_MARGIN, Math.min(vw - size - DRAG_MARGIN, pos.x))),
    y: Math.round(Math.max(DRAG_MARGIN, Math.min(vh - size - DRAG_MARGIN, pos.y))),
  };
}

function getDefaultOrbPos(size: number, vw: number, vh: number): OrbPos {
  const bottomOffset = vw <= 768 ? 84 : 18;
  const rightOffset = vw <= 768 ? 12 : 20;
  return clampOrbPos(
    { x: vw - size - rightOffset, y: vh - size - bottomOffset },
    size,
    vw,
    vh,
  );
}

function loadSavedOrbPos(size: number, vw: number, vh: number): OrbPos {
  try {
    const raw = localStorage.getItem(POS_STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as Partial<OrbPos>;
      if (typeof parsed.x === "number" && Number.isFinite(parsed.x) && typeof parsed.y === "number" && Number.isFinite(parsed.y)) {
        return clampOrbPos({ x: parsed.x, y: parsed.y }, size, vw, vh);
      }
    }
  } catch {
    // Ignore storage read errors
  }
  return getDefaultOrbPos(size, vw, vh);
}

function unwrapArray<T>(payload: unknown): T[] {
  if (Array.isArray(payload)) return payload as T[];
  if (payload && typeof payload === "object") {
    const obj = payload as Record<string, unknown>;
    if (Array.isArray(obj.items)) return obj.items as T[];
    if (obj.data && Array.isArray(obj.data)) return obj.data as T[];
    if (obj.data && typeof obj.data === "object") {
      const inner = obj.data as Record<string, unknown>;
      if (Array.isArray(inner.items)) return inner.items as T[];
    }
  }
  return [];
}

function getTargetRoute(
  intent: Exclude<VoiceDraftIntent, "unknown" | "unsupported">,
  draft: VoiceDraftResponse["draft"],
  targetId?: string | null,
): string | null {
  switch (intent) {
    case "navigate":
      return draft.navigatePath || null;
    case "create_note":
      return "/notes";
    case "open_note":
      return targetId ? `/notes/${targetId}` : null;
    case "pin_note":
      return targetId ? "/notes" : null;
    case "restore_note":
      return targetId ? "/notes/trash" : null;
    case "update_note":
    case "share_note":
    case "add_comment":
    case "update_todo":
      return targetId ? `/notes/${targetId}` : null;
    case "create_todo":
      return targetId ? `/notes/${targetId}` : "/todos";
    case "open_todo":
      return draft.todoId && targetId ? `/notes/${targetId}` : null;
    case "create_wallet":
      return "/wallets";
    case "open_wallet":
    case "view_wallet_report":
    case "update_wallet":
    case "create_transaction":
    case "update_transaction":
    case "create_transfer":
      return targetId ? `/wallets/${targetId}` : null;
    case "find_transaction":
      return draft.transactionId && targetId ? `/wallets/${targetId}` : null;
    case "share_wallet":
      return targetId ? `/wallets/${targetId}/settings` : null;
    case "update_profile":
      return "/profile";
    default:
      return null;
  }
}

function resolveTargetKind(intent: VoiceDraftIntent): "note" | "wallet" | null {
  if (NOTE_TARGET_REQUIRED_INTENTS.includes(intent)) return "note";
  if (WALLET_TARGET_REQUIRED_INTENTS.includes(intent)) return "wallet";
  return null;
}

function isRouteTargetId(path: string, prefix: "/notes/" | "/wallets/"): string | null {
  if (!path.startsWith(prefix)) return null;
  const rest = path.slice(prefix.length).split("/")[0]?.trim();
  if (!rest || rest === "trash") return null;
  return rest;
}

export function VoiceAgentWidget({ currentUserKey }: Props) {
  const location = useLocation();
  const navigate = useNavigate();

  const [mode, setMode] = useState<BubbleMode>("closed");
  const [manualText, setManualText] = useState("");
  const [apiError, setApiError] = useState<string | null>(null);
  const [lastResponse, setLastResponse] = useState<VoiceDraftResponse | null>(null);
  const [activeEvidence, setActiveEvidence] = useState<VoiceEvidenceRecord | null>(null);
  const [evidenceHistory, setEvidenceHistory] = useState<VoiceEvidenceRecord[]>(() =>
    getVoiceEvidence(currentUserKey),
  );
  const [notesContext, setNotesContext] = useState<VoiceDraftTargetItem[]>([]);
  const [walletsContext, setWalletsContext] = useState<VoiceDraftTargetItem[]>([]);
  const [selectedTargetId, setSelectedTargetId] = useState("");
  const [viewport, setViewport] = useState(getViewportSize);
  const [orbPos, setOrbPos] = useState<OrbPos>(() => {
    const vp = getViewportSize();
    return loadSavedOrbPos(getOrbDimension(false, vp.width), vp.width, vp.height);
  });
  const [isDragging, setIsDragging] = useState(false);

  const analyzeAbortRef = useRef<AbortController | null>(null);
  const orbPosRef = useRef<OrbPos>(orbPos);
  const suppressClickRef = useRef(false);
  const dragRef = useRef<{
    pointerId: number;
    startX: number;
    startY: number;
    originX: number;
    originY: number;
    moved: boolean;
  } | null>(null);

  useEffect(() => {
    orbPosRef.current = orbPos;
  }, [orbPos]);

  useEffect(() => {
    const onResize = () => {
      const vp = getViewportSize();
      setViewport(vp);
      setOrbPos((prev) => clampOrbPos(prev, getOrbDimension(false, vp.width), vp.width, vp.height));
    };
    window.addEventListener("resize", onResize);
    return () => window.removeEventListener("resize", onResize);
  }, []);

  useEffect(() => {
    setEvidenceHistory(getVoiceEvidence(currentUserKey));
  }, [currentUserKey]);

  const loadContext = useCallback(async (pathname: string) => {
    const activeNoteId = isRouteTargetId(pathname, "/notes/");
    const activeWalletId = isRouteTargetId(pathname, "/wallets/");

    const [notesRes, walletsRes, todosRes, txRes] = await Promise.allSettled([
      api.get("/notes", {
        params: { page: 1, pageSize: 50, sortBy: "updatedAt", sortDirection: "desc" },
      }),
      api.get("/wallets"),
      activeNoteId ? api.get(`/notes/${activeNoteId}/todos`) : Promise.resolve(null),
      activeWalletId
        ? api.get(`/wallets/${activeWalletId}/transactions`, { params: { page: 1, pageSize: 30 } })
        : Promise.resolve(null),
    ]);

    const notes: VoiceDraftTargetItem[] =
      notesRes.status === "fulfilled"
        ? unwrapArray<Note>(notesRes.value.data).map((n) => ({
            id: n.id,
            name: n.title || "Ghi chú không tiêu đề",
            canManage: Boolean(n.canManage ?? n.isOwner ?? true),
          }))
        : [];

    const wallets: VoiceDraftTargetItem[] =
      walletsRes.status === "fulfilled"
        ? unwrapArray<Wallet>(walletsRes.value.data).map((w) => ({
            id: w.id,
            name: w.name || "Ví chưa đặt tên",
            canManage: Boolean(w.canManage ?? true),
          }))
        : [];

    const todos: VoiceDraftTodoItem[] =
      todosRes.status === "fulfilled" && todosRes.value
        ? unwrapArray<{ id: string; noteId?: string; title: string }>(todosRes.value.data).map((t) => ({
            id: t.id,
            noteId: t.noteId || activeNoteId || "",
            title: t.title,
          }))
        : [];

    const transactions: VoiceDraftTransactionItem[] =
      txRes.status === "fulfilled" && txRes.value
        ? unwrapArray<Transaction>(txRes.value.data).map((tx) => ({
            id: tx.id,
            walletId: tx.walletId || activeWalletId || "",
            description: tx.description || "",
            amount: tx.amount,
            type: tx.type,
            transactionDate: tx.transactionDate,
          }))
        : [];

    setNotesContext(notes);
    setWalletsContext(wallets);

    return { notes, wallets, todos, transactions, activeNoteId, activeWalletId };
  }, []);

  const dispatchDraftToForm = useCallback(
    (response: VoiceDraftResponse, overrideTargetId?: string) => {
      if (response.intent === "unknown" || response.intent === "unsupported") return;

      const resolvedTargetId =
        overrideTargetId ||
        (response.intent === "create_transfer"
          ? response.draft.fromWalletId || response.draft.targetId
          : response.draft.targetId) ||
        undefined;

      const route = getTargetRoute(response.intent, response.draft, resolvedTargetId);
      if (!route) return;

      const handoff: AiDraftHandoffState = {
        intent: response.intent,
        transcript: response.transcript,
        createdAt: new Date().toISOString(),
        source: response.source,
        draft: {
          ...response.draft,
          targetId: resolvedTargetId ?? response.draft.targetId ?? null,
        },
        missingFields: response.missingFields,
      };

      navigate(route, { state: { aiDraft: handoff } });
    },
    [navigate],
  );

  const analyzeTranscript = useCallback(
    async (rawText: string) => {
      const cleaned = rawText.trim();
      if (!cleaned) {
        setMode("closed");
        return;
      }

      if (analyzeAbortRef.current) {
        analyzeAbortRef.current.abort();
      }
      const controller = new AbortController();
      analyzeAbortRef.current = controller;

      setApiError(null);
      setLastResponse(null);
      setSelectedTargetId("");
      setMode("analyzing");

      const currentPath = location.pathname;
      const tempRecord: VoiceEvidenceRecord = {
        id: `${Date.now()}`,
        createdAt: new Date().toISOString(),
        transcript: cleaned,
        intent: "unknown",
        summary: "Đang phân tích câu nói...",
        source: "fallback",
        targetName: null,
        missingFields: [],
      };
      setActiveEvidence(tempRecord);

      try {
        const ctx = await loadContext(currentPath);
        if (controller.signal.aborted) return;

        const { data } = await api.post<ApiResponse<VoiceDraftResponse>>(
          "/ai/voice-draft",
          {
            transcript: cleaned,
            currentPath,
            clientNowIso: new Date().toISOString(),
            notes: ctx.notes,
            wallets: ctx.wallets,
            todos: ctx.todos,
            transactions: ctx.transactions,
          },
          { signal: controller.signal },
        );

        const result = data.data;
        const targetKind = resolveTargetKind(result.intent);
        let fallbackTargetId =
          result.intent === "create_transfer"
            ? result.draft.fromWalletId || result.draft.targetId
            : result.draft.targetId;

        if (!fallbackTargetId && targetKind === "note" && ctx.activeNoteId) {
          fallbackTargetId = ctx.activeNoteId;
        } else if (!fallbackTargetId && targetKind === "wallet" && ctx.activeWalletId) {
          fallbackTargetId = ctx.activeWalletId;
        }

        const record: VoiceEvidenceRecord = {
          id: `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
          createdAt: new Date().toISOString(),
          transcript: result.transcript || cleaned,
          intent: result.intent,
          summary: result.summary,
          source: result.source,
          targetName: result.draft.targetName,
          missingFields: result.missingFields,
        };

        const updatedHistory = saveVoiceEvidence(record, currentUserKey);
        setEvidenceHistory(updatedHistory);
        setActiveEvidence(record);
        setLastResponse({
          ...result,
          draft: {
            ...result.draft,
            targetId: fallbackTargetId ?? result.draft.targetId ?? null,
          },
        });
        setMode("evidence");

        if (result.intent !== "unknown" && result.intent !== "unsupported") {
          const route = getTargetRoute(result.intent, result.draft, fallbackTargetId);
          if (route) {
            dispatchDraftToForm(result, fallbackTargetId ?? undefined);
          } else {
            const list = targetKind === "wallet" ? ctx.wallets : ctx.notes;
            setSelectedTargetId(list[0]?.id ?? "");
          }
        }
      } catch (err: unknown) {
        if (controller.signal.aborted) return;
        setApiError(extractApiError(err, "Không thể phân tích câu nói. Hãy thử lại."));
        setMode("evidence");
      }
    },
    [currentUserKey, dispatchDraftToForm, loadContext, location.pathname],
  );

  const handleVoiceComplete = useCallback(
    (finalText: string, errorMessage?: string | null) => {
      if (!finalText.trim()) {
        if (errorMessage) {
          setMode("evidence");
          return;
        }
        setMode((prev) => (prev === "listening" ? "closed" : prev));
        return;
      }
      void analyzeTranscript(finalText);
    },
    [analyzeTranscript],
  );

  const voice = useVoiceRecognition({ onComplete: handleVoiceComplete });

  const liveSpeechText = useMemo(() => {
    return `${voice.transcript} ${voice.interimTranscript}`.trim();
  }, [voice.interimTranscript, voice.transcript]);

  const handleOrbClick = () => {
    if (suppressClickRef.current) {
      suppressClickRef.current = false;
      return;
    }
    if (mode === "analyzing") return;

    if (voice.listening) {
      voice.stop();
      return;
    }

    if (!voice.supported) {
      setMode("manual");
      return;
    }

    setApiError(null);
    setLastResponse(null);
    setMode("listening");
    voice.start();
  };

  const handleCancelListening = () => {
    voice.cancel();
    setMode(activeEvidence ? "evidence" : "closed");
  };

  const handleManualSubmit = (event: FormEvent) => {
    event.preventDefault();
    const cleaned = manualText.trim();
    if (!cleaned) return;
    setManualText("");
    void analyzeTranscript(cleaned);
  };

  const needsTargetSelection = useMemo(() => {
    if (!lastResponse || lastResponse.intent === "unknown" || lastResponse.intent === "unsupported") return null;
    if (
      (lastResponse.intent === "view_wallet_report" || lastResponse.intent === "navigate") &&
      lastResponse.draft.targetName
    ) {
      return null;
    }
    if (lastResponse.intent === "navigate" && lastResponse.draft.walletSettingsTab && !lastResponse.draft.targetId) {
      return "wallet";
    }
    const kind = resolveTargetKind(lastResponse.intent);
    if (!kind) return null;
    const hasTarget = Boolean(
      lastResponse.intent === "create_transfer"
        ? lastResponse.draft.fromWalletId || lastResponse.draft.targetId
        : lastResponse.draft.targetId,
    );
    return hasTarget ? null : kind;
  }, [lastResponse]);

  const targetOptions = needsTargetSelection === "wallet" ? walletsContext : notesContext;

  const handleConfirmTarget = () => {
    if (!lastResponse || !selectedTargetId) return;
    if (lastResponse.intent === "navigate" && lastResponse.draft.walletSettingsTab) {
      const updated: VoiceDraftResponse = {
        ...lastResponse,
        draft: {
          ...lastResponse.draft,
          targetId: selectedTargetId,
          navigatePath: `/wallets/${selectedTargetId}/settings?tab=${lastResponse.draft.walletSettingsTab}`,
        },
      };
      dispatchDraftToForm(updated, selectedTargetId);
      return;
    }
    dispatchDraftToForm(lastResponse, selectedTargetId);
  };

  const showBubble = mode !== "closed";
  const orbState: LiquidOrbState = voice.listening
    ? "listen"
    : mode === "analyzing"
      ? "think"
      : "idle";
  const orbSize = getOrbDimension(orbState !== "idle", viewport.width);
  const clampedOrbPos = clampOrbPos(orbPos, orbSize, viewport.width, viewport.height);

  const startDrag = (event: ReactPointerEvent<HTMLElement>, ignoreInteractiveChildren = false) => {
    if (event.pointerType === "mouse" && event.button !== 0) return;
    if (
      ignoreInteractiveChildren &&
      (event.target as HTMLElement | null)?.closest("button, input, select, a")
    ) {
      return;
    }

    dragRef.current = {
      pointerId: event.pointerId,
      startX: event.clientX,
      startY: event.clientY,
      originX: clampedOrbPos.x,
      originY: clampedOrbPos.y,
      moved: false,
    };

    try {
      event.currentTarget.setPointerCapture(event.pointerId);
    } catch {
      // Ignore capture failure on unsupported targets
    }
  };

  const moveDrag = (event: ReactPointerEvent<HTMLElement>) => {
    const drag = dragRef.current;
    if (!drag || drag.pointerId !== event.pointerId) return;

    const dx = event.clientX - drag.startX;
    const dy = event.clientY - drag.startY;
    if (!drag.moved && Math.hypot(dx, dy) > 6) {
      drag.moved = true;
      setIsDragging(true);
    }

    if (drag.moved) {
      const next = clampOrbPos(
        { x: drag.originX + dx, y: drag.originY + dy },
        orbSize,
        viewport.width,
        viewport.height,
      );
      orbPosRef.current = next;
      setOrbPos(next);
    }
  };

  const endDrag = (event: ReactPointerEvent<HTMLElement>) => {
    const drag = dragRef.current;
    if (!drag || drag.pointerId !== event.pointerId) return;

    const wasMoved = drag.moved;
    dragRef.current = null;
    setIsDragging(false);

    try {
      event.currentTarget.releasePointerCapture(event.pointerId);
    } catch {
      // Ignore release failure
    }

    if (wasMoved) {
      suppressClickRef.current = true;
      window.setTimeout(() => {
        suppressClickRef.current = false;
      }, 90);
      try {
        localStorage.setItem(POS_STORAGE_KEY, JSON.stringify(orbPosRef.current));
      } catch {
        // Ignore storage quota errors
      }
    }
  };

  const bubbleWidth = Math.min(390, Math.max(260, viewport.width - DRAG_MARGIN * 2));
  const bubbleLeft = Math.max(
    DRAG_MARGIN,
    Math.min(viewport.width - bubbleWidth - DRAG_MARGIN, clampedOrbPos.x + orbSize - bubbleWidth),
  );
  const placeBelow = clampedOrbPos.y < 260;
  const bubbleStyle: CSSProperties = {
    left: bubbleLeft,
    right: "auto",
    width: bubbleWidth,
    ...(placeBelow
      ? { top: clampedOrbPos.y + orbSize + 12, bottom: "auto" }
      : { bottom: viewport.height - clampedOrbPos.y + 12, top: "auto" }),
  };

  const orbStyle: CSSProperties = {
    left: clampedOrbPos.x,
    top: clampedOrbPos.y,
    right: "auto",
    bottom: "auto",
  };

  return (
    <>
      <aside
        className={`ai-orb-bubble ${showBubble ? "show" : ""} ${isDragging ? "is-dragging" : ""}`}
        style={bubbleStyle}
        aria-label="Nội dung đã nói"
        aria-hidden={!showBubble}
      >
          <div
            className={`ai-orb-bubble-head ${isDragging ? "is-dragging" : ""}`}
            onPointerDown={(e) => startDrag(e, true)}
            onPointerMove={moveDrag}
            onPointerUp={endDrag}
            onPointerCancel={endDrag}
          >
            <div className="ai-orb-bubble-title">
              <span
                className={`ai-orb-dot ${
                  voice.listening ? "is-live" : mode === "analyzing" ? "is-busy" : ""
                }`}
              />
              <span>
                {voice.listening
                  ? "Đang ghi âm..."
                  : mode === "analyzing"
                    ? "Đang điều hướng..."
                    : mode === "history"
                      ? `Bằng chứng (${evidenceHistory.length})`
                      : mode === "manual"
                        ? "Nhập lệnh nháp"
                        : "Bằng chứng đã nói"}
              </span>
            </div>
            <div className="ai-orb-bubble-tools">
              <button
                type="button"
                className={`ai-mini-btn ${mode === "manual" ? "is-active" : ""}`}
                onClick={() => {
                  if (voice.listening) voice.cancel();
                  setMode(mode === "manual" ? (activeEvidence ? "evidence" : "closed") : "manual");
                }}
                title="Nhập lệnh bằng phím"
                aria-label="Nhập lệnh bằng phím"
              >
                <Keyboard size={13} />
              </button>
              <button
                type="button"
                className={`ai-mini-btn ${mode === "history" ? "is-active" : ""}`}
                onClick={() => {
                  if (voice.listening) voice.cancel();
                  setMode(mode === "history" ? (activeEvidence ? "evidence" : "closed") : "history");
                }}
                title="Lịch sử bằng chứng"
                aria-label="Lịch sử bằng chứng"
              >
                <History size={13} />
              </button>
              <button
                type="button"
                className="ai-mini-btn"
                onClick={() => {
                  if (voice.listening) voice.cancel();
                  setMode("closed");
                }}
                title="Thu gọn"
                aria-label="Thu gọn"
              >
                <X size={13} />
              </button>
            </div>
          </div>

          {mode === "listening" && (
            <div className="ai-orb-bubble-body">
              <p className="ai-evidence-quote">
                {liveSpeechText
                  ? `“${liveSpeechText}”`
                  : "Hãy nói hết câu của bạn, sau đó bấm lại nút tròn để phân tích..."}
              </p>
              <div className="ai-bubble-hint">
                Nói xong bấm lại nút tròn hoặc bấm Phân tích
              </div>
              {voice.error && <div className="ai-bubble-error">{voice.error}</div>}
              <div className="ai-bubble-actions">
                <button type="button" className="ai-bubble-ghost" onClick={handleCancelListening}>
                  Hủy
                </button>
                <button
                  type="button"
                  className="ai-bubble-primary"
                  onClick={() => voice.stop()}
                  disabled={!voice.listening}
                >
                  Phân tích
                </button>
              </div>
            </div>
          )}

          {mode === "analyzing" && (
            <div className="ai-orb-bubble-body">
              {activeEvidence && (
                <p className="ai-evidence-quote">“{activeEvidence.transcript}”</p>
              )}
              <div className="ai-analyzing-row">
                <Loader2 size={14} className="ai-spin" />
                <span>Đang đọc ý định và mở form...</span>
              </div>
            </div>
          )}

          {mode === "manual" && (
            <div className="ai-orb-bubble-body">
              {voice.error && <div className="ai-bubble-error">{voice.error}</div>}
              <form className="ai-manual-row" onSubmit={handleManualSubmit}>
                <input
                  className="ai-manual-input"
                  autoFocus
                  value={manualText}
                  onChange={(e) => setManualText(e.target.value)}
                  placeholder="Ví dụ: Tạo ghi chú ngày mai kiểm tra"
                />
                <button type="submit" className="ai-bubble-primary" aria-label="Gửi lệnh">
                  <Send size={13} />
                </button>
              </form>
            </div>
          )}

          {mode === "evidence" && (() => {
            const currentIntent = lastResponse?.intent ?? activeEvidence?.intent;
            const isUnsupported = currentIntent === "unsupported";
            const isNotFound = Boolean(
              lastResponse &&
              (STRICT_LOOKUP_INTENTS.includes(lastResponse.intent) ||
                (lastResponse.intent === "view_wallet_report" && Boolean(lastResponse.draft.targetName))) &&
              lastResponse.intent !== "unknown" &&
              lastResponse.intent !== "unsupported" &&
              !needsTargetSelection &&
              getTargetRoute(
                lastResponse.intent as Exclude<VoiceDraftIntent, "unknown" | "unsupported">,
                lastResponse.draft,
                lastResponse.draft.targetId,
              ) === null,
            );
            const hideSummaryMeta = isUnsupported || isNotFound;

            return (
              <div className="ai-orb-bubble-body">
                {activeEvidence && (
                  <>
                    <p className="ai-evidence-quote">“{activeEvidence.transcript}”</p>
                    {!hideSummaryMeta && (
                      <div className="ai-evidence-meta">
                        <span className="ai-evidence-summary">{activeEvidence.summary}</span>
                        {lastResponse && (
                          <span className="ai-source-pill">
                            {lastResponse.source === "gemini" ? "Gemini" : "Offline"}
                          </span>
                        )}
                      </div>
                    )}
                  </>
                )}

                {isUnsupported && !apiError && (
                  <div className="ai-bubble-refusal">
                    <Info size={14} />
                    <span>{activeEvidence?.summary || "Tôi không thể thực hiện công việc này."}</span>
                  </div>
                )}

                {isNotFound && !apiError && (
                  <div className="ai-bubble-refusal">
                    <Info size={14} />
                    <span>{activeEvidence?.summary || "Không tìm thấy mục bạn yêu cầu trong hệ thống."}</span>
                  </div>
                )}

                {voice.error && <div className="ai-bubble-error">{voice.error}</div>}
                {apiError && <div className="ai-bubble-error">{apiError}</div>}

                {lastResponse?.intent === "unknown" && !apiError && (
                  <div className="ai-bubble-warn">
                    Chưa rõ thao tác cần mở. Hãy bấm lại orb để nói rõ hơn hoặc chuyển sang phím.
                  </div>
                )}

                {needsTargetSelection && (
                  <div className="ai-target-picker">
                    <label className="ai-target-label">
                      Chọn {needsTargetSelection === "wallet" ? "ví" : "ghi chú"} đích:
                    </label>
                    <div className="ai-target-row">
                      <select
                        className="ai-target-select"
                        value={selectedTargetId}
                        onChange={(e) => setSelectedTargetId(e.target.value)}
                      >
                        <option value="">
                          -- Chọn {needsTargetSelection === "wallet" ? "ví" : "ghi chú"} --
                        </option>
                        {targetOptions.map((item) => (
                          <option key={item.id} value={item.id}>
                            {item.name}
                          </option>
                        ))}
                      </select>
                      <button
                        type="button"
                        className="ai-bubble-primary"
                        disabled={!selectedTargetId}
                        onClick={handleConfirmTarget}
                      >
                        Mở form
                        <ArrowRight size={13} />
                      </button>
                    </div>
                  </div>
                )}
              </div>
            );
          })()}

          {mode === "history" && (
            <div className="ai-orb-bubble-body">
              {evidenceHistory.length === 0 ? (
                <div className="ai-evidence-empty">Chưa có bằng chứng giọng nói nào.</div>
              ) : (
                <>
                  <div className="ai-history-list">
                    {evidenceHistory.slice(0, 8).map((item) => (
                      <div key={item.id} className="ai-history-item">
                        <div className="ai-history-quote">“{item.transcript}”</div>
                        <div className="ai-history-sub">{item.summary}</div>
                      </div>
                    ))}
                  </div>
                  <div className="ai-bubble-actions">
                    <button
                      type="button"
                      className="ai-bubble-ghost"
                      onClick={() => {
                        clearVoiceEvidence(currentUserKey);
                        setEvidenceHistory([]);
                        setActiveEvidence(null);
                      }}
                    >
                      <Trash2 size={12} />
                      Xóa lịch sử
                    </button>
                  </div>
                </>
              )}
            </div>
          )}
      </aside>

      <LiquidVoiceOrb
        state={orbState}
        style={orbStyle}
        isDragging={isDragging}
        onClick={handleOrbClick}
        onPointerDown={(e) => startDrag(e, false)}
        onPointerMove={moveDrag}
        onPointerUp={endDrag}
        onPointerCancel={endDrag}
        ariaLabel={voice.listening ? "Dừng ghi âm và phân tích" : "Bấm để nói chuyện với AI"}
        title={
          voice.listening
            ? "Đang ghi âm — chạm lần nữa để phân tích (kéo để di chuyển)"
            : "Chạm để nói hoặc kéo để di chuyển"
        }
      />
    </>
  );
}
