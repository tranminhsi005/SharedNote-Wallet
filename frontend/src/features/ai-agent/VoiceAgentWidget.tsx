import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import {
  ArrowRight,
  History,
  Info,
  Keyboard,
  Loader2,
  Mic,
  MicOff,
  Send,
  Trash2,
  X,
} from "lucide-react";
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
];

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
  targetId?: string | null,
): string | null {
  switch (intent) {
    case "create_note":
      return "/notes";
    case "update_note":
    case "share_note":
    case "add_comment":
    case "update_todo":
      return targetId ? `/notes/${targetId}` : null;
    case "create_todo":
      return targetId ? `/notes/${targetId}` : "/todos";
    case "create_wallet":
      return "/wallets";
    case "update_wallet":
    case "create_transaction":
    case "update_transaction":
    case "create_transfer":
      return targetId ? `/wallets/${targetId}` : null;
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

  const analyzeAbortRef = useRef<AbortController | null>(null);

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

      const route = getTargetRoute(response.intent, resolvedTargetId);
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
          const route = getTargetRoute(result.intent, fallbackTargetId);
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
    dispatchDraftToForm(lastResponse, selectedTargetId);
  };

  const showBubble = mode !== "closed";

  return (
    <>
      {showBubble && (
        <aside className="ai-orb-bubble" aria-label="Bằng chứng và điều khiển giọng nói AI">
          <div className="ai-orb-bubble-head">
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
                  <MicOff size={13} />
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
            const isUnsupported =
              lastResponse?.intent === "unsupported" || activeEvidence?.intent === "unsupported";
            return (
              <div className="ai-orb-bubble-body">
                {activeEvidence && (
                  <>
                    <p className="ai-evidence-quote">“{activeEvidence.transcript}”</p>
                    {!isUnsupported && (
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
      )}

      <button
        type="button"
        className={`ai-neon-orb ${voice.listening ? "is-listening" : ""}`}
        onClick={handleOrbClick}
        aria-label={voice.listening ? "Dừng ghi âm và phân tích" : "Bấm để nói lệnh AI"}
        title={
          voice.listening
            ? "Đang ghi âm — bấm lại nút tròn để bắt đầu phân tích"
            : "Bấm để nói lệnh AI"
        }
      >
        <span className="ai-neon-orb-ring" aria-hidden="true" />
        <span className="ai-neon-orb-core" aria-hidden="true">
          {mode === "analyzing" ? (
            <Loader2 size={22} className="ai-spin" />
          ) : voice.listening ? (
            <MicOff size={22} />
          ) : (
            <Mic size={22} />
          )}
        </span>
      </button>
    </>
  );
}
