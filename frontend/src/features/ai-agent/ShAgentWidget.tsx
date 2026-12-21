import {
  Fragment,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type CSSProperties,
  type FormEvent,
  type KeyboardEvent,
  type PointerEvent as ReactPointerEvent,
  type ReactNode,
} from "react";
import { useQueryClient } from "@tanstack/react-query";
import { useLocation, useNavigate } from "react-router-dom";
import {
  ArrowUpRight,
  Maximize2,
  Mic,
  MicOff,
  Minimize2,
  Phone,
  PhoneOff,
  Send,
  Trash2,
  Volume2,
  VolumeX,
  X,
} from "lucide-react";
import { api } from "../../lib/apiClient";
import { extractApiError } from "../../lib/format";
import type { ApiResponse } from "../../lib/types";
import { LiquidVoiceOrb, type LiquidOrbState } from "./LiquidVoiceOrb";
import { ShDinoMascot, type DinoMood } from "./ShDinoMascot";
import { isSafeInternalRoute, resolvePageContext } from "./pageContext";
import { formatCallDuration, formatLocalIso } from "./speechUtils";
import type {
  AiDraftHandoffState,
  ShAgentChatRequest,
  ShAgentChatResponse,
  ShAgentChoiceOption,
  ShAgentHistoryMessage,
  ShAgentUiAction,
  ShChatMessage,
  ShLiveVoiceOption,
} from "./types";
import { useShLiveCall } from "./useShLiveCall";
import { useVoiceRecognition } from "./useVoiceRecognition";

type Props = {
  currentUserKey?: string;
};

type LauncherPos = { x: number; y: number };

const LAUNCHER_POS_KEY = "sharednote_sh_launcher_pos_v1";
const CHAT_STORAGE_PREFIX = "sharednote_sh_chat_v1";
const DRAG_MARGIN = 12;

const GREETING_TEXT =
  "Xin chào! Mình là SH. Bạn có thể nhắn tin hoặc bấm micro để hỏi dữ liệu, điều hướng trang hoặc điền sẵn bản nháp nhé.";

function createGreetingMessage(): ShChatMessage {
  return {
    id: "sh-greeting",
    role: "ai",
    text: GREETING_TEXT,
    createdAt: new Date().toISOString(),
  };
}

function getViewport() {
  if (typeof window === "undefined") return { width: 1280, height: 800 };
  return { width: window.innerWidth, height: window.innerHeight };
}

function getLauncherSize(vw: number) {
  return vw <= 640 ? 64 : 74;
}

function clampPos(pos: LauncherPos, size: number, vw: number, vh: number): LauncherPos {
  return {
    x: Math.round(Math.max(DRAG_MARGIN, Math.min(vw - size - DRAG_MARGIN, pos.x))),
    y: Math.round(Math.max(DRAG_MARGIN, Math.min(vh - size - DRAG_MARGIN, pos.y))),
  };
}

function getDefaultPos(size: number, vw: number, vh: number): LauncherPos {
  const bottomOffset = vw <= 640 ? 84 : 20;
  const rightOffset = vw <= 640 ? 12 : 22;
  return clampPos({ x: vw - size - rightOffset, y: vh - size - bottomOffset }, size, vw, vh);
}

function loadSavedPos(size: number, vw: number, vh: number): LauncherPos {
  try {
    const raw = localStorage.getItem(LAUNCHER_POS_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as Partial<LauncherPos>;
      if (
        typeof parsed.x === "number" &&
        Number.isFinite(parsed.x) &&
        typeof parsed.y === "number" &&
        Number.isFinite(parsed.y)
      ) {
        return clampPos({ x: parsed.x, y: parsed.y }, size, vw, vh);
      }
    }
  } catch {
    // Ignore storage read errors
  }
  return getDefaultPos(size, vw, vh);
}

function chatStorageKey(userKey?: string) {
  return userKey ? `${CHAT_STORAGE_PREFIX}:${userKey}` : CHAT_STORAGE_PREFIX;
}

function loadChatHistory(userKey?: string): ShChatMessage[] {
  try {
    const raw = sessionStorage.getItem(chatStorageKey(userKey));
    if (raw) {
      const parsed = JSON.parse(raw);
      if (Array.isArray(parsed) && parsed.length > 0) {
        return parsed.slice(-40);
      }
    }
  } catch {
    // Ignore storage read errors
  }
  return [createGreetingMessage()];
}

function saveChatHistory(messages: ShChatMessage[], userKey?: string) {
  try {
    sessionStorage.setItem(chatStorageKey(userKey), JSON.stringify(messages.slice(-40)));
  } catch {
    // Ignore storage quota errors
  }
}

function renderInlineFormatted(line: string): ReactNode[] {
  const parts = line.split(/(\*\*[^*]+\*\*|`[^`]+`)/g);
  return parts.map((part, idx) => {
    if (part.startsWith("**") && part.endsWith("**") && part.length > 4) {
      return <strong key={idx}>{part.slice(2, -2)}</strong>;
    }
    if (part.startsWith("`") && part.endsWith("`") && part.length > 2) {
      return (
        <code key={idx} className="sh-inline-code">
          {part.slice(1, -1)}
        </code>
      );
    }
    return <Fragment key={idx}>{part}</Fragment>;
  });
}

function FormattedMessageBody({ text }: { text: string }) {
  const lines = text.split("\n");
  return (
    <div className="sh-msg-text">
      {lines.map((line, i) => (
        <Fragment key={i}>
          {renderInlineFormatted(line)}
          {i < lines.length - 1 && <br />}
        </Fragment>
      ))}
    </div>
  );
}

function buildHandoffFromAction(
  action: ShAgentUiAction,
  transcript: string,
  source: "gemini" | "fallback" | "guard",
): AiDraftHandoffState | null {
  if (
    action.type === "none" ||
    action.intent === "unknown" ||
    action.intent === "unsupported" ||
    action.intent === "chat_answer"
  ) {
    return null;
  }

  return {
    intent: action.intent,
    transcript,
    createdAt: new Date().toISOString(),
    source: source === "gemini" ? "gemini" : "fallback",
    draft: action.draft ?? {},
    missingFields: action.missingFields ?? [],
  };
}

function resolveMascotMood(
  listening: boolean,
  speaking: boolean,
  busy: boolean,
  lastAiMsg?: ShChatMessage,
): DinoMood {
  if (speaking) return "speak";
  if (listening) return "listen";
  if (busy) return "think";
  if (lastAiMsg?.refused) return "refuse";
  if (lastAiMsg?.action && lastAiMsg.action.type !== "none") return "happy";
  return "idle";
}

function computePanelStyle(
  viewport: { width: number; height: number },
  clampedPos: LauncherPos,
  launcherSize: number,
): CSSProperties {
  if (viewport.width <= 640) return {};

  const panelWidth = Math.min(440, Math.max(300, viewport.width - DRAG_MARGIN * 2));
  const panelHeight = Math.min(640, Math.max(400, viewport.height - 110));
  const panelLeft = Math.max(
    DRAG_MARGIN,
    Math.min(viewport.width - panelWidth - DRAG_MARGIN, clampedPos.x + launcherSize - panelWidth),
  );
  const openBelow =
    clampedPos.y < panelHeight + 24 && viewport.height - clampedPos.y - launcherSize > 260;

  return {
    left: panelLeft,
    width: panelWidth,
    height: panelHeight,
    ...(openBelow
      ? { top: clampedPos.y + launcherSize + 12, bottom: "auto" }
      : { bottom: viewport.height - clampedPos.y + 12, top: "auto" }),
  };
}

function getActionBadgePrefix(action: ShAgentUiAction): string {
  if (action.intent === "toggle_todo") return "Đã đánh dấu";
  if (action.intent === "filter_todos") return "Đã lọc";
  if (action.type === "draft") return "Đã điền nháp";
  if (action.type === "highlight") return "Đã định vị";
  return "Đã điều hướng";
}

function ShChatMessageItem({
  message,
  sending,
  onSelectChoice,
  onExecuteAction,
}: {
  message: ShChatMessage;
  sending: boolean;
  onSelectChoice: (replyText: string) => void;
  onExecuteAction: (action: ShAgentUiAction, handoff: AiDraftHandoffState | null) => void;
}) {
  return (
    <div
      className={`sh-m ${message.role === "user" ? "sh-me" : "sh-ai"} ${message.refused ? "is-refused" : ""}`}
    >
      <FormattedMessageBody text={message.text} />

      {message.role === "ai" && message.choices && message.choices.length > 0 && (
        <div className="sh-choice-list" role="group" aria-label="Chọn đối tượng">
          {message.choices.map((choice) => (
            <button
              key={choice.id}
              type="button"
              className="sh-choice-btn"
              disabled={sending}
              onClick={() => onSelectChoice(choice.replyText)}
            >
              {choice.label}
            </button>
          ))}
        </div>
      )}

      {message.role === "ai" &&
        message.action &&
        message.action.type !== "none" &&
        isSafeInternalRoute(message.action.navigatePath) && (
          <div className="sh-action-pill">
            <span>
              {getActionBadgePrefix(message.action)}:{" "}
              {message.action.targetLabel || resolvePageContext(message.action.navigatePath).pageTitle}
            </span>
            <button
              type="button"
              className="sh-action-btn"
              onClick={() => onExecuteAction(message.action!, message.handoff ?? null)}
            >
              Mở lại <ArrowUpRight size={13} />
            </button>
          </div>
        )}
    </div>
  );
}

export function ShAgentWidget({ currentUserKey }: Props) {
  const location = useLocation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [open, setOpen] = useState(false);
  const [messages, setMessages] = useState<ShChatMessage[]>(() => loadChatHistory(currentUserKey));
  const [inputText, setInputText] = useState("");
  const [sending, setSending] = useState(false);

  // Voice overlay state matching Chat với FS.html
  const [voiceOpen, setVoiceOpen] = useState(false);
  const [voicePhase, setVoicePhase] = useState<"idle" | "listen" | "think">("idle");
  const [voiceStatusText, setVoiceStatusText] = useState("Đang nghe…");

  const [viewport, setViewport] = useState(getViewport);
  const launcherSize = getLauncherSize(viewport.width);
  const [pos, setPos] = useState<LauncherPos>(() => {
    const vp = getViewport();
    return loadSavedPos(getLauncherSize(vp.width), vp.width, vp.height);
  });
  const [isDragging, setIsDragging] = useState(false);

  const logRef = useRef<HTMLDivElement | null>(null);
  const inputRef = useRef<HTMLInputElement | null>(null);
  const voiceBoxRef = useRef<HTMLParagraphElement | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  const messagesRef = useRef<ShChatMessage[]>(messages);
  const setLiveMinimizedRef = useRef<(minimized: boolean) => void>(() => {});
  const posRef = useRef<LauncherPos>(pos);
  const suppressClickRef = useRef(false);
  const submitPendingVoiceRef = useRef(false);
  const dragRef = useRef<{
    pointerId: number;
    startX: number;
    startY: number;
    originX: number;
    originY: number;
    moved: boolean;
  } | null>(null);

  useEffect(() => {
    messagesRef.current = messages;
  }, [messages]);

  const pageContext = useMemo(
    () => resolvePageContext(location.pathname, location.search),
    [location.pathname, location.search],
  );

  useEffect(() => {
    posRef.current = pos;
  }, [pos]);

  useEffect(() => {
    setMessages(loadChatHistory(currentUserKey));
  }, [currentUserKey]);

  useEffect(() => {
    saveChatHistory(messages, currentUserKey);
  }, [messages, currentUserKey]);

  useEffect(() => {
    const onResize = () => {
      const vp = getViewport();
      setViewport(vp);
      setPos((prev) => clampPos(prev, getLauncherSize(vp.width), vp.width, vp.height));
    };
    window.addEventListener("resize", onResize);
    return () => window.removeEventListener("resize", onResize);
  }, []);

  useEffect(() => {
    if (open && logRef.current) {
      logRef.current.scrollTop = logRef.current.scrollHeight;
    }
  }, [messages, sending, open]);

  useEffect(() => {
    if (open && !voiceOpen) {
      const t = window.setTimeout(() => inputRef.current?.focus(), 140);
      return () => window.clearTimeout(t);
    }
  }, [open, voiceOpen]);

  const executeUiAction = useCallback(
    (action: ShAgentUiAction, handoff: AiDraftHandoffState | null) => {
      if (action.type === "none") return;
      if (!isSafeInternalRoute(action.navigatePath)) return;

      navigate(action.navigatePath, {
        state: handoff ? { aiDraft: handoff } : undefined,
      });
    },
    [navigate],
  );

  const invalidateTodoQueries = useCallback(() => {
    void queryClient.invalidateQueries({ queryKey: ["todos"] });
    void queryClient.invalidateQueries({ queryKey: ["notes"] });
    void queryClient.invalidateQueries({ queryKey: ["overview-report"] });
  }, [queryClient]);

  const getChatHistoryForLive = useCallback((): ShAgentHistoryMessage[] => {
    return messagesRef.current
      .filter((m) => m.id !== "sh-greeting")
      .slice(-14)
      .map((m) => ({
        role: m.role === "user" ? ("user" as const) : ("model" as const),
        text: m.text,
      }));
  }, []);

  const handleLiveUiAction = useCallback(
    (
      action: ShAgentUiAction,
      transcript: string,
      source: "gemini" | "fallback",
      invalidateQueries: boolean,
    ) => {
      if (invalidateQueries) {
        invalidateTodoQueries();
      }
      if (action.type !== "none") {
        const handoff = buildHandoffFromAction(action, transcript, source);
        executeUiAction(action, handoff);
        if (typeof window !== "undefined" && window.innerWidth <= 640) {
          setLiveMinimizedRef.current(true);
        }
      }
    },
    [executeUiAction, invalidateTodoQueries],
  );

  const handleLiveCommitTurn = useCallback(
    ({
      userText,
      aiText,
      source,
      refused,
      action,
      choices,
      toolsUsed,
    }: {
      userText: string;
      aiText: string;
      source: "gemini" | "fallback" | "guard";
      refused?: boolean;
      action?: ShAgentUiAction | null;
      choices?: ShAgentChoiceOption[];
      toolsUsed?: string[];
    }) => {
      const now = Date.now();
      const handoff = action ? buildHandoffFromAction(action, userText, source) : null;
      const nextMsgs: ShChatMessage[] = [];
      if (userText.trim()) {
        nextMsgs.push({
          id: `u-live-${now}-${Math.random().toString(36).slice(2, 6)}`,
          role: "user",
          text: userText.trim(),
          createdAt: new Date(now).toISOString(),
          inputMode: "voice",
        });
      }
      if (aiText.trim()) {
        nextMsgs.push({
          id: `a-live-${now + 1}-${Math.random().toString(36).slice(2, 6)}`,
          role: "ai",
          text: aiText.trim(),
          createdAt: new Date(now + 1).toISOString(),
          source,
          grounded: true,
          refused,
          toolsUsed,
          action: action ?? null,
          choices: choices ?? [],
          handoff,
        });
      }
      if (nextMsgs.length > 0) {
        setMessages((prev) => [...prev, ...nextMsgs]);
      }
    },
    [],
  );

  const liveCall = useShLiveCall({
    pageContext,
    getHistory: getChatHistoryForLive,
    onUiAction: handleLiveUiAction,
    onCommitTurn: handleLiveCommitTurn,
  });

  useEffect(() => {
    setLiveMinimizedRef.current = liveCall.setMinimized;
  }, [liveCall.setMinimized]);

  const sendToSh = useCallback(
    async (rawText: string, inputMode: "text" | "voice") => {
      const text = rawText.trim();
      if (!text || sending) return;

      if (abortRef.current) {
        abortRef.current.abort();
      }
      const controller = new AbortController();
      abortRef.current = controller;

      const userMsg: ShChatMessage = {
        id: `u-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
        role: "user",
        text,
        createdAt: new Date().toISOString(),
        inputMode,
      };

      const historyPayload = messages
        .filter((m) => m.id !== "sh-greeting")
        .slice(-14)
        .map((m) => ({
          role: m.role === "user" ? ("user" as const) : ("model" as const),
          text: m.text,
        }));

      setMessages((prev) => [...prev, userMsg]);
      setSending(true);

      try {
        const payload: ShAgentChatRequest = {
          message: text,
          inputMode,
          clientNowIso: formatLocalIso(new Date()),
          pageContext,
          history: historyPayload,
        };

        const { data } = await api.post<ApiResponse<ShAgentChatResponse>>(
          "/ai/chat",
          payload,
          { signal: controller.signal },
        );

        const res = data.data;
        const handoff = buildHandoffFromAction(res.action, text, res.source);

        const aiMsg: ShChatMessage = {
          id: `a-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
          role: "ai",
          text: res.reply,
          createdAt: new Date().toISOString(),
          source: res.source,
          grounded: res.grounded,
          refused: res.refused,
          toolsUsed: res.toolsUsed,
          action: res.action,
          choices: res.choices ?? [],
          handoff,
        };

        setMessages((prev) => [...prev, aiMsg]);

        if (
          res.action?.intent === "toggle_todo" ||
          res.toolsUsed?.includes("set_todos_completion")
        ) {
          invalidateTodoQueries();
        }

        if (res.action && res.action.type !== "none") {
          executeUiAction(res.action, handoff);
        }
      } catch (err: unknown) {
        if (controller.signal.aborted) return;
        const errText = extractApiError(err, "Không thể kết nối với SH lúc này. Bạn thử lại nhé.");
        setMessages((prev) => [
          ...prev,
          {
            id: `e-${Date.now()}`,
            role: "ai",
            text: errText,
            createdAt: new Date().toISOString(),
            refused: true,
          },
        ]);
      } finally {
        setSending(false);
        setVoicePhase("idle");
        setVoiceOpen(false);
      }
    },
    [executeUiAction, invalidateTodoQueries, messages, pageContext, sending],
  );

  const handleVoiceComplete = useCallback(
    (finalText: string, errorMessage?: string | null) => {
      const cleaned = finalText.trim();
      if (submitPendingVoiceRef.current) {
        submitPendingVoiceRef.current = false;
        if (cleaned) {
          void sendToSh(cleaned, "voice");
        } else {
          setVoicePhase("idle");
          setVoiceStatusText(errorMessage || "Chưa nghe rõ giọng nói. Chạm quả cầu để nói lại");
        }
        return;
      }

      setVoicePhase("idle");
      if (errorMessage) {
        setVoiceStatusText(errorMessage);
      } else {
        setVoiceStatusText("Đã nghe xong. Chạm quả cầu để nói lại");
      }
    },
    [sendToSh],
  );

  const voice = useVoiceRecognition({ onComplete: handleVoiceComplete });

  const liveSpokenText = useMemo(
    () => `${voice.transcript} ${voice.interimTranscript}`.trim(),
    [voice.interimTranscript, voice.transcript],
  );

  useEffect(() => {
    if (voiceOpen && voiceBoxRef.current) {
      voiceBoxRef.current.scrollTop = voiceBoxRef.current.scrollHeight;
    }
  }, [liveSpokenText, voiceOpen]);

  const startListeningSession = () => {
    submitPendingVoiceRef.current = false;
    voice.reset();
    setVoicePhase("listen");
    setVoiceStatusText("Đang nghe…");
    voice.start();
  };

  const openVoiceOverlay = () => {
    if (sending || liveCall.active) return;
    setOpen(true);
    setVoiceOpen(true);
    submitPendingVoiceRef.current = false;
    voice.reset();

    if (!voice.supported) {
      setVoicePhase("idle");
      setVoiceStatusText("Trình duyệt không hỗ trợ micro. Hãy đóng và nhập tin nhắn cho SH.");
      return;
    }

    startListeningSession();
  };

  const handleToggleLiveCall = () => {
    if (liveCall.active) {
      liveCall.endCall();
      return;
    }
    if (voiceOpen) {
      closeVoiceOverlay();
    }
    setOpen(true);
    void liveCall.startCall();
  };

  const closeVoiceOverlay = () => {
    submitPendingVoiceRef.current = false;
    voice.cancel();
    setVoicePhase("idle");
    setVoiceOpen(false);
  };

  const handleOrbTap = () => {
    if (voicePhase === "think") return;
    if (voice.listening) {
      submitPendingVoiceRef.current = false;
      voice.stop();
      setVoicePhase("idle");
      setVoiceStatusText("Đã nghe xong. Chạm quả cầu để nói lại");
      return;
    }

    if (!voice.supported) {
      setVoiceStatusText("Trình duyệt không hỗ trợ Web Speech API.");
      return;
    }

    startListeningSession();
  };

  const handleAnalyzeVoice = () => {
    if (voicePhase === "think") return;
    if (voice.listening) {
      setVoicePhase("think");
      setVoiceStatusText("Đang phân tích…");
      submitPendingVoiceRef.current = true;
      voice.stop();
      return;
    }

    const cleaned = liveSpokenText.trim();
    if (!cleaned) return;
    setVoicePhase("think");
    setVoiceStatusText("Đang phân tích…");
    void sendToSh(cleaned, "voice");
  };

  const handleFormSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (!inputText.trim() || sending) return;
    const text = inputText;
    setInputText("");
    void sendToSh(text, "text");
  };

  const handleInputKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Escape") {
      setOpen(false);
    }
  };

  const clearConversation = () => {
    if (sending) return;
    setMessages([createGreetingMessage()]);
  };

  // Draggable floating Dino launcher
  const startDrag = (event: ReactPointerEvent<HTMLElement>) => {
    if (event.pointerType === "mouse" && event.button !== 0) return;
    dragRef.current = {
      pointerId: event.pointerId,
      startX: event.clientX,
      startY: event.clientY,
      originX: pos.x,
      originY: pos.y,
      moved: false,
    };
    try {
      event.currentTarget.setPointerCapture(event.pointerId);
    } catch {
      // Ignore capture errors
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
      const next = clampPos(
        { x: drag.originX + dx, y: drag.originY + dy },
        launcherSize,
        viewport.width,
        viewport.height,
      );
      posRef.current = next;
      setPos(next);
    }
  };

  const endDrag = (event: ReactPointerEvent<HTMLElement>) => {
    const drag = dragRef.current;
    if (!drag || drag.pointerId !== event.pointerId) return;
    const moved = drag.moved;
    dragRef.current = null;
    setIsDragging(false);
    try {
      event.currentTarget.releasePointerCapture(event.pointerId);
    } catch {
      // Ignore release errors
    }
    if (moved) {
      suppressClickRef.current = true;
      window.setTimeout(() => {
        suppressClickRef.current = false;
      }, 90);
      try {
        localStorage.setItem(LAUNCHER_POS_KEY, JSON.stringify(posRef.current));
      } catch {
        // Ignore storage errors
      }
    }
  };

  const handleLauncherClick = () => {
    if (suppressClickRef.current) {
      suppressClickRef.current = false;
      return;
    }
    setOpen((prev) => !prev);
  };

  const clampedPos = clampPos(pos, launcherSize, viewport.width, viewport.height);
  const launcherStyle: CSSProperties = {
    left: clampedPos.x,
    top: clampedPos.y,
    width: launcherSize,
    height: launcherSize,
  };

  const lastAiMsg = [...messages].reverse().find((m) => m.role === "ai");
  const isLiveSpeaking = liveCall.active && liveCall.phase === "speaking";
  const isLiveListening = liveCall.active && liveCall.phase === "listening" && !liveCall.muted;
  const isLiveThinking = liveCall.active && (liveCall.phase === "thinking" || liveCall.phase === "connecting");
  const mascotMood = resolveMascotMood(
    voice.listening || isLiveListening,
    isLiveSpeaking,
    sending || voicePhase === "think" || isLiveThinking,
    lastAiMsg,
  );

  const orbState: LiquidOrbState = voice.listening
    ? "listen"
    : voicePhase === "think" || sending
      ? "think"
      : "idle";

  const liveOrbState: LiquidOrbState =
    liveCall.phase === "speaking"
      ? "speak"
      : liveCall.phase === "thinking" || liveCall.phase === "connecting"
        ? "think"
        : liveCall.phase === "listening" && !liveCall.muted
          ? "listen"
          : "idle";

  const livePhaseLabel =
    liveCall.phase === "connecting"
      ? "Đang kết nối…"
      : liveCall.phase === "speaking"
        ? "SH đang nói"
        : liveCall.phase === "thinking"
          ? "SH đang xử lý…"
          : liveCall.phase === "error"
            ? "Cần kiểm tra micro"
            : liveCall.muted
              ? "Mic đang tắt"
              : "Đang nghe bạn";

  const panelStyle = computePanelStyle(viewport, clampedPos, launcherSize);

  return (
    <>
      <button
        type="button"
        className={`sh-launcher ${open ? "is-open" : ""} ${isDragging ? "is-dragging" : ""}`}
        style={launcherStyle}
        onClick={handleLauncherClick}
        onPointerDown={startDrag}
        onPointerMove={moveDrag}
        onPointerUp={endDrag}
        onPointerCancel={endDrag}
        aria-label={open ? "Thu gọn trợ lý SH" : "Mở trò chuyện với SH"}
        aria-expanded={open}
        title="Trò chuyện với SH"
      >
        <span className="sh-launcher-ring" aria-hidden="true" />
        <span className="sh-launcher-inner">
          <ShDinoMascot size={launcherSize - 12} mood={mascotMood} />
        </span>
        <span className="sh-launcher-badge">SH</span>
      </button>

      {open && (
        <section
          className="sh-app"
          style={panelStyle}
          role="dialog"
          aria-label="Chat với SH"
        >
          <header className="sh-header">
            <div className="sh-logo" title="Bấm vào SH để tương tác!">
              <ShDinoMascot size={36} mood={mascotMood} interactive />
            </div>
            <div className="sh-header-title">
              <div className="sh-header-row">
                <b>SH</b>
                <span className="sh-page-pill">
                  {pageContext.pageTitle}
                </span>
              </div>
              <small className="sh-header-sub">
                Chỉ đọc DB của bạn · Điều hướng &amp; điền nháp
              </small>
            </div>
            <div className="sh-header-tools">
              <button
                type="button"
                className={`sh-icon-btn sh-call-btn ${liveCall.active ? "is-live" : ""}`}
                onClick={handleToggleLiveCall}
                disabled={sending && !liveCall.active}
                aria-label={liveCall.active ? "Kết thúc cuộc gọi với SH" : "Gọi trò chuyện trực tiếp với SH"}
                title={liveCall.active ? "Kết thúc cuộc gọi" : "Gọi trực tiếp với SH (2 chiều)"}
              >
                {liveCall.active ? <PhoneOff size={15} /> : <Phone size={15} />}
              </button>
              <button
                type="button"
                className="sh-icon-btn"
                onClick={clearConversation}
                disabled={sending}
                aria-label="Xóa lịch sử trò chuyện"
                title="Cuộc trò chuyện mới"
              >
                <Trash2 size={15} />
              </button>
              <button
                type="button"
                className="sh-icon-btn"
                onClick={() => {
                  if (voiceOpen) closeVoiceOverlay();
                  setOpen(false);
                }}
                aria-label="Đóng cửa sổ chat"
                title={liveCall.active ? "Thu gọn (giữ cuộc gọi)" : "Đóng"}
              >
                <X size={16} />
              </button>
            </div>
          </header>

          <div id="sh-log" ref={logRef} className="sh-log" aria-live="polite">
            {messages.map((m) => (
              <ShChatMessageItem
                key={m.id}
                message={m}
                sending={sending}
                onSelectChoice={(replyText) => void sendToSh(replyText, "text")}
                onExecuteAction={executeUiAction}
              />
            ))}

            {sending && (
              <div className="sh-m sh-ai" aria-label="SH đang suy nghĩ">
                <span className="sh-dots">
                  <i />
                  <i />
                  <i />
                </span>
              </div>
            )}
          </div>

          <form className="sh-bar" onSubmit={handleFormSubmit}>
            <input
              ref={inputRef}
              className="sh-input"
              value={inputText}
              onChange={(e) => setInputText(e.target.value)}
              onKeyDown={handleInputKeyDown}
              placeholder="Nhắn cho SH…"
              aria-label="Tin nhắn cho SH"
              disabled={sending}
              maxLength={2000}
            />
            <button
              type="button"
              className="sh-round"
              onClick={openVoiceOverlay}
              disabled={sending || liveCall.active}
              aria-label="Nói chuyện bằng giọng nói"
              title="Nói bằng giọng nói"
            >
              <Mic size={20} />
            </button>
            <button
              type="submit"
              className="sh-round sh-send"
              disabled={sending || !inputText.trim()}
              aria-label="Gửi"
              title="Gửi tin nhắn"
            >
              <Send size={18} />
            </button>
          </form>

          <section
            className={`sh-voice ${voiceOpen ? "show" : ""}`}
            aria-label="Trò chuyện bằng giọng nói với SH"
            aria-hidden={!voiceOpen}
          >
            <p ref={voiceBoxRef} className="sh-voice-box" aria-live="polite">
              {liveSpokenText || (voice.listening ? "Đang nghe bạn…" : "Nhấn quả cầu để bắt đầu nói…")}
            </p>

            <div className="sh-voice-orb-wrap">
              <LiquidVoiceOrb
                state={orbState}
                onClick={handleOrbTap}
                ariaLabel="Dừng hoặc nói lại"
                title={voice.listening ? "Bấm để dừng nghe" : "Bấm để nói lại"}
                className="sh-voice-orb"
              />
            </div>

            <p className="sh-voice-status">{voice.error || voiceStatusText}</p>

            <div className="sh-voice-acts">
              <button type="button" className="sh-voice-cancel" onClick={closeVoiceOverlay}>
                Hủy
              </button>
              <button
                type="button"
                className="sh-voice-go"
                onClick={handleAnalyzeVoice}
                disabled={voicePhase === "think" || !liveSpokenText.trim()}
              >
                Phân tích
              </button>
            </div>
          </section>

          <section
            className={`sh-live-overlay ${liveCall.active && !liveCall.minimized ? "show" : ""}`}
            aria-label="Cuộc gọi trực tiếp 2 chiều với SH"
            aria-hidden={!(liveCall.active && !liveCall.minimized)}
          >
            <div className="sh-live-topbar">
              <div className="sh-live-badge">
                <span className={`sh-live-dot is-${liveCall.phase}`} aria-hidden="true" />
                <strong>SH Live</strong>
                <span className="sh-live-mode-tag">
                  {liveCall.mode === "gemini-live" ? "Gemini Live" : "Đàm thoại 2 chiều"}
                </span>
                <span className="sh-live-timer">{formatCallDuration(liveCall.durationSec)}</span>
              </div>
              <div className="sh-live-top-actions">
                {liveCall.mode === "gemini-live" && (
                  <select
                    className="sh-live-voice-select"
                    value={liveCall.voiceName}
                    onChange={(e) => liveCall.setVoiceName(e.target.value as ShLiveVoiceOption)}
                    aria-label="Chọn giọng nói của SH"
                    title="Áp dụng cho cuộc gọi tiếp theo"
                  >
                    <option value="Aoede">Aoede</option>
                    <option value="Kore">Kore</option>
                    <option value="Puck">Puck</option>
                    <option value="Zephyr">Zephyr</option>
                  </select>
                )}
                <button
                  type="button"
                  className="sh-icon-btn"
                  onClick={() => liveCall.setMinimized(true)}
                  aria-label="Thu nhỏ cuộc gọi để xem trang"
                  title="Thu nhỏ cuộc gọi"
                >
                  <Minimize2 size={15} />
                </button>
              </div>
            </div>

            {liveCall.lastActionLabel && (
              <button
                type="button"
                className="sh-live-action-toast"
                onClick={() => liveCall.setMinimized(true)}
                title="Thu nhỏ cuộc gọi để xem trang"
              >
                <span>{liveCall.lastActionLabel}</span>
                <span className="sh-live-action-view">Xem trang</span>
              </button>
            )}

            <div className="sh-live-center">
              <div className="sh-voice-orb-wrap sh-live-orb-wrap">
                <LiquidVoiceOrb
                  state={liveOrbState}
                  audioLevel={liveCall.audioLevel}
                  onClick={() => {
                    if (liveCall.phase === "speaking") {
                      liveCall.interruptSpeaking();
                    } else {
                      liveCall.toggleMute();
                    }
                  }}
                  ariaLabel={liveCall.phase === "speaking" ? "Ngắt lời SH" : "Bật hoặc tắt mic"}
                  title={
                    liveCall.phase === "speaking"
                      ? "Chạm để ngắt lời SH"
                      : liveCall.muted
                        ? "Bấm để bật mic"
                        : "Bấm để tắt mic"
                  }
                  className="sh-voice-orb"
                />
              </div>

              <p className="sh-live-status">{liveCall.error || liveCall.statusNote || livePhaseLabel}</p>

              <div className="sh-live-caption" aria-live="polite">
                {liveCall.userCaption && (
                  <p className="sh-live-caption-user">
                    <span>Bạn:</span> {liveCall.userCaption}
                  </p>
                )}
                {liveCall.aiCaption && (
                  <p className="sh-live-caption-ai">
                    <span>SH:</span> {liveCall.aiCaption}
                  </p>
                )}
                {!liveCall.userCaption && !liveCall.aiCaption && (
                  <p className="sh-live-caption-hint">
                    Hãy nói tự nhiên — SH sẽ vừa thao tác trên SharedNote vừa trả lời bằng giọng nói.
                  </p>
                )}
              </div>

              {liveCall.choices.length > 0 && (
                <div className="sh-choice-list sh-live-choices" role="group" aria-label="Chọn đối tượng">
                  {liveCall.choices.map((choice) => (
                    <button
                      key={choice.id}
                      type="button"
                      className="sh-choice-btn"
                      onClick={() => liveCall.sendChoice(choice.replyText)}
                    >
                      {choice.label}
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className="sh-live-controls">
              <button
                type="button"
                className={`sh-live-ctrl ${liveCall.muted ? "is-muted" : ""}`}
                onClick={liveCall.toggleMute}
                aria-label={liveCall.muted ? "Bật microphone" : "Tắt microphone"}
                title={liveCall.muted ? "Bật mic" : "Tắt mic"}
              >
                {liveCall.muted ? <MicOff size={19} /> : <Mic size={19} />}
              </button>
              <button
                type="button"
                className={`sh-live-ctrl ${liveCall.speakerMuted ? "is-muted" : ""}`}
                onClick={liveCall.toggleSpeakerMute}
                aria-label={liveCall.speakerMuted ? "Bật loa SH" : "Tắt loa SH"}
                title={liveCall.speakerMuted ? "Bật giọng SH" : "Tắt giọng SH"}
              >
                {liveCall.speakerMuted ? <VolumeX size={19} /> : <Volume2 size={19} />}
              </button>
              <button
                type="button"
                className="sh-live-ctrl sh-live-hangup"
                onClick={liveCall.endCall}
                aria-label="Kết thúc cuộc gọi"
                title="Kết thúc cuộc gọi"
              >
                <PhoneOff size={20} />
              </button>
            </div>
          </section>
        </section>
      )}

      {liveCall.active && (!open || liveCall.minimized) && (
        <aside className="sh-live-mini" role="status" aria-label="Cuộc gọi trực tiếp SH đang hoạt động">
          <span className={`sh-live-dot is-${liveCall.phase}`} aria-hidden="true" />
          <div className="sh-live-mini-text">
            <strong>
              SH Live · {formatCallDuration(liveCall.durationSec)}
            </strong>
            <small>
              {liveCall.lastActionLabel ||
                (liveCall.phase === "speaking" && liveCall.aiCaption
                  ? liveCall.aiCaption
                  : livePhaseLabel)}
            </small>
          </div>
          <button
            type="button"
            className={`sh-live-mini-btn ${liveCall.muted ? "is-muted" : ""}`}
            onClick={liveCall.toggleMute}
            aria-label={liveCall.muted ? "Bật mic" : "Tắt mic"}
            title={liveCall.muted ? "Bật mic" : "Tắt mic"}
          >
            {liveCall.muted ? <MicOff size={15} /> : <Mic size={15} />}
          </button>
          <button
            type="button"
            className="sh-live-mini-btn"
            onClick={() => {
              setOpen(true);
              liveCall.setMinimized(false);
            }}
            aria-label="Mở rộng cuộc gọi"
            title="Mở rộng cuộc gọi"
          >
            <Maximize2 size={15} />
          </button>
          <button
            type="button"
            className="sh-live-mini-btn is-hangup"
            onClick={liveCall.endCall}
            aria-label="Kết thúc cuộc gọi"
            title="Kết thúc cuộc gọi"
          >
            <PhoneOff size={15} />
          </button>
        </aside>
      )}
    </>
  );
}
