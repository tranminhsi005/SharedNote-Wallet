import { useCallback, useEffect, useRef, useState } from "react";
import { api } from "../../lib/apiClient";
import { extractApiError } from "../../lib/format";
import type { ApiResponse } from "../../lib/types";
import {
  buildLiveWebSocketUrl,
  createMicWorkletBlobUrl,
  float32ToPcm16Base64,
  formatLocalIso,
  formatTextForSpeech,
  pcm16Base64ToFloat32,
  pickBestVietnameseVoice,
  splitSpeechChunks,
} from "./speechUtils";
import type {
  ShAgentChatRequest,
  ShAgentChatResponse,
  ShAgentChoiceOption,
  ShAgentHistoryMessage,
  ShAgentPageContext,
  ShAgentUiAction,
  ShLiveCallMode,
  ShLiveCallPhase,
  ShLiveTicketResponse,
  ShLiveVoiceOption,
} from "./types";

const VOICE_STORAGE_KEY = "sharednote_sh_live_voice_v1";
const ALLOWED_VOICES: ShLiveVoiceOption[] = ["Aoede", "Kore", "Puck", "Zephyr"];
const SILENCE_COMMIT_MS = 1150;
const RESUME_LISTEN_DELAY_MS = 220;

interface SpeechRecognitionAltLike {
  transcript: string;
}

interface SpeechRecognitionResLike {
  isFinal: boolean;
  length: number;
  [index: number]: SpeechRecognitionAltLike;
}

interface SpeechRecognitionEventLike {
  results: {
    length: number;
    [index: number]: SpeechRecognitionResLike;
  };
}

interface SpeechRecognitionErrorLike {
  error: string;
}

interface SpeechRecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  maxAlternatives: number;
  onstart: (() => void) | null;
  onresult: ((e: SpeechRecognitionEventLike) => void) | null;
  onerror: ((e: SpeechRecognitionErrorLike) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
  abort: () => void;
}

type SpeechRecognitionCtor = new () => SpeechRecognitionLike;

function getSpeechRecognitionCtor(): SpeechRecognitionCtor | null {
  if (typeof window === "undefined") return null;
  const win = window as unknown as {
    SpeechRecognition?: SpeechRecognitionCtor;
    webkitSpeechRecognition?: SpeechRecognitionCtor;
  };
  return win.SpeechRecognition ?? win.webkitSpeechRecognition ?? null;
}

function loadSavedVoice(): ShLiveVoiceOption {
  try {
    const raw = localStorage.getItem(VOICE_STORAGE_KEY);
    if (raw && ALLOWED_VOICES.includes(raw as ShLiveVoiceOption)) {
      return raw as ShLiveVoiceOption;
    }
  } catch {
    // Ignore storage read errors
  }
  return "Aoede";
}

function extractActionLabel(action: ShAgentUiAction): string {
  if (action.targetLabel) return action.targetLabel;
  if (action.intent === "filter_todos") return "Đã lọc công việc";
  if (action.intent === "toggle_todo") return "Đã cập nhật trạng thái công việc";
  if (action.type === "draft") return "Đã điền sẵn bản nháp";
  if (action.type === "highlight") return "Đã định vị mục";
  return "Đã chuyển trang";
}

function normalizeUiAction(raw: unknown): ShAgentUiAction | null {
  if (!raw || typeof raw !== "object") return null;
  const obj = raw as Record<string, unknown>;
  const type = (obj.type ?? obj.Type) as ShAgentUiAction["type"] | undefined;
  const intent = (obj.intent ?? obj.Intent) as ShAgentUiAction["intent"] | undefined;
  if (!type || !intent) return null;

  const navigatePath = (obj.navigatePath ?? obj.NavigatePath ?? null) as string | null;
  const targetLabel = (obj.targetLabel ?? obj.TargetLabel ?? null) as string | null;
  const draft = (obj.draft ?? obj.Draft ?? null) as ShAgentUiAction["draft"];
  const missingFields = Array.isArray(obj.missingFields ?? obj.MissingFields)
    ? ((obj.missingFields ?? obj.MissingFields) as ShAgentUiAction["missingFields"])
    : [];

  return {
    type,
    intent,
    navigatePath,
    targetLabel,
    draft,
    missingFields,
  };
}

export interface UseShLiveCallOptions {
  pageContext: ShAgentPageContext;
  getHistory: () => ShAgentHistoryMessage[];
  onUiAction: (action: ShAgentUiAction, transcript: string, source: "gemini" | "fallback", invalidateQueries: boolean) => void;
  onCommitTurn: (params: {
    userText: string;
    aiText: string;
    source: "gemini" | "fallback" | "guard";
    refused?: boolean;
    action?: ShAgentUiAction | null;
    choices?: ShAgentChoiceOption[];
    toolsUsed?: string[];
  }) => void;
}

type IncomingLiveMessage = {
  type?: string;
  mode?: ShLiveCallMode;
  model?: string;
  voiceName?: string;
  reason?: string;
  role?: "user" | "ai";
  text?: string;
  mimeType?: string;
  data?: string;
  finalUserText?: string;
  finalAiText?: string;
  action?: ShAgentUiAction;
  invalidateQueries?: boolean;
  choices?: ShAgentChoiceOption[];
  tools?: string[];
  message?: string;
};

export function useShLiveCall({
  pageContext,
  getHistory,
  onUiAction,
  onCommitTurn,
}: UseShLiveCallOptions) {
  const [active, setActive] = useState(false);
  const [minimized, setMinimized] = useState(false);
  const [mode, setMode] = useState<ShLiveCallMode>("gemini-live");
  const [phase, setPhase] = useState<ShLiveCallPhase>("idle");
  const [muted, setMuted] = useState(false);
  const [speakerMuted, setSpeakerMuted] = useState(false);
  const [audioLevel, setAudioLevel] = useState(0);
  const [durationSec, setDurationSec] = useState(0);
  const [userCaption, setUserCaption] = useState("");
  const [aiCaption, setAiCaption] = useState("");
  const [statusNote, setStatusNote] = useState("");
  const [lastActionLabel, setLastActionLabel] = useState<string | null>(null);
  const [choices, setChoices] = useState<ShAgentChoiceOption[]>([]);
  const [voiceName, setVoiceNameState] = useState<ShLiveVoiceOption>(loadSavedVoice);
  const [error, setError] = useState<string | null>(null);

  const pageContextRef = useRef(pageContext);
  const getHistoryRef = useRef(getHistory);
  const onUiActionRef = useRef(onUiAction);
  const onCommitTurnRef = useRef(onCommitTurn);

  useEffect(() => {
    pageContextRef.current = pageContext;
  }, [pageContext]);

  useEffect(() => {
    getHistoryRef.current = getHistory;
  }, [getHistory]);

  useEffect(() => {
    onUiActionRef.current = onUiAction;
  }, [onUiAction]);

  useEffect(() => {
    onCommitTurnRef.current = onCommitTurn;
  }, [onCommitTurn]);

  const activeRef = useRef(false);
  const modeRef = useRef<ShLiveCallMode>("gemini-live");
  const phaseRef = useRef<ShLiveCallPhase>("idle");
  const mutedRef = useRef(false);
  const speakerMutedRef = useRef(false);
  const voiceNameRef = useRef<ShLiveVoiceOption>(voiceName);

  const wsRef = useRef<WebSocket | null>(null);
  const wsReadyRef = useRef(false);
  const abortRef = useRef<AbortController | null>(null);

  const micStreamRef = useRef<MediaStream | null>(null);
  const captureCtxRef = useRef<AudioContext | null>(null);
  const workletNodeRef = useRef<AudioWorkletNode | null>(null);
  const scriptNodeRef = useRef<ScriptProcessorNode | null>(null);
  const workletBlobUrlRef = useRef<string | null>(null);

  const playCtxRef = useRef<AudioContext | null>(null);
  const playGainRef = useRef<GainNode | null>(null);
  const nextPlayTimeRef = useRef(0);
  const activeSourcesRef = useRef<Set<AudioBufferSourceNode>>(new Set());

  const recognitionRef = useRef<SpeechRecognitionLike | null>(null);
  const recognitionBufferRef = useRef("");
  const silenceTimerRef = useRef<number | null>(null);
  const resumeTimerRef = useRef<number | null>(null);
  const actionToastTimerRef = useRef<number | null>(null);
  const durationTimerRef = useRef<number | null>(null);
  const speakingPulseTimerRef = useRef<number | null>(null);

  const activeUtteranceRef = useRef<SpeechSynthesisUtterance | null>(null);
  const speechQueueRef = useRef<string[]>([]);
  const speechGenRef = useRef(0);
  const cachedVoiceRef = useRef<SpeechSynthesisVoice | null>(null);

  const lastUserTurnRef = useRef("");
  const lastAiTurnRef = useRef("");
  const lastTurnActionRef = useRef<ShAgentUiAction | null>(null);
  const lastTurnChoicesRef = useRef<ShAgentChoiceOption[]>([]);

  const updatePhase = useCallback((next: ShLiveCallPhase) => {
    phaseRef.current = next;
    setPhase(next);
  }, []);

  const flashActionLabel = useCallback((label: string) => {
    setLastActionLabel(label);
    if (actionToastTimerRef.current !== null) {
      window.clearTimeout(actionToastTimerRef.current);
    }
    actionToastTimerRef.current = window.setTimeout(() => {
      actionToastTimerRef.current = null;
      setLastActionLabel(null);
    }, 4500);
  }, []);

  // Preload Vietnamese speechSynthesis voices when available
  useEffect(() => {
    if (typeof window === "undefined" || !("speechSynthesis" in window)) return;
    const refreshVoices = () => {
      cachedVoiceRef.current = pickBestVietnameseVoice(window.speechSynthesis.getVoices());
    };
    refreshVoices();
    window.speechSynthesis.addEventListener?.("voiceschanged", refreshVoices);
    return () => {
      window.speechSynthesis.removeEventListener?.("voiceschanged", refreshVoices);
    };
  }, []);

  const clearTimers = useCallback(() => {
    if (silenceTimerRef.current !== null) {
      window.clearTimeout(silenceTimerRef.current);
      silenceTimerRef.current = null;
    }
    if (resumeTimerRef.current !== null) {
      window.clearTimeout(resumeTimerRef.current);
      resumeTimerRef.current = null;
    }
    if (speakingPulseTimerRef.current !== null) {
      window.clearInterval(speakingPulseTimerRef.current);
      speakingPulseTimerRef.current = null;
    }
  }, []);

  const stopPcmPlayback = useCallback(() => {
    for (const src of activeSourcesRef.current) {
      try {
        src.stop();
        src.disconnect();
      } catch {
        // Ignore already stopped source nodes
      }
    }
    activeSourcesRef.current.clear();
    if (playCtxRef.current) {
      nextPlayTimeRef.current = playCtxRef.current.currentTime;
    } else {
      nextPlayTimeRef.current = 0;
    }
  }, []);

  const cancelSpeechSynthesis = useCallback(() => {
    speechGenRef.current += 1;
    speechQueueRef.current = [];
    activeUtteranceRef.current = null;
    if (speakingPulseTimerRef.current !== null) {
      window.clearInterval(speakingPulseTimerRef.current);
      speakingPulseTimerRef.current = null;
    }
    if (typeof window !== "undefined" && "speechSynthesis" in window) {
      try {
        window.speechSynthesis.cancel();
      } catch {
        // Ignore cancel errors
      }
    }
  }, []);

  const stopRecognition = useCallback(() => {
    if (silenceTimerRef.current !== null) {
      window.clearTimeout(silenceTimerRef.current);
      silenceTimerRef.current = null;
    }
    if (resumeTimerRef.current !== null) {
      window.clearTimeout(resumeTimerRef.current);
      resumeTimerRef.current = null;
    }
    if (recognitionRef.current) {
      const rec = recognitionRef.current;
      recognitionRef.current = null;
      rec.onstart = null;
      rec.onresult = null;
      rec.onerror = null;
      rec.onend = null;
      try {
        rec.abort();
      } catch {
        // Ignore abort errors
      }
    }
    recognitionBufferRef.current = "";
  }, []);

  const cleanupGeminiResources = useCallback(() => {
    wsReadyRef.current = false;
    if (wsRef.current) {
      const ws = wsRef.current;
      wsRef.current = null;
      ws.onopen = null;
      ws.onmessage = null;
      ws.onerror = null;
      ws.onclose = null;
      try {
        if (ws.readyState === WebSocket.OPEN) {
          ws.send(JSON.stringify({ type: "end" }));
        }
        ws.close();
      } catch {
        // Ignore close errors
      }
    }

    if (workletNodeRef.current) {
      try {
        workletNodeRef.current.port.onmessage = null;
        workletNodeRef.current.disconnect();
      } catch {
        // Ignore disconnect errors
      }
      workletNodeRef.current = null;
    }

    if (scriptNodeRef.current) {
      try {
        scriptNodeRef.current.onaudioprocess = null;
        scriptNodeRef.current.disconnect();
      } catch {
        // Ignore disconnect errors
      }
      scriptNodeRef.current = null;
    }

    if (captureCtxRef.current) {
      const ctx = captureCtxRef.current;
      captureCtxRef.current = null;
      void ctx.close().catch(() => {});
    }

    if (workletBlobUrlRef.current) {
      URL.revokeObjectURL(workletBlobUrlRef.current);
      workletBlobUrlRef.current = null;
    }

    if (micStreamRef.current) {
      for (const track of micStreamRef.current.getTracks()) {
        try {
          track.stop();
        } catch {
          // Ignore track stop errors
        }
      }
      micStreamRef.current = null;
    }

    stopPcmPlayback();
    if (playCtxRef.current) {
      const pCtx = playCtxRef.current;
      playCtxRef.current = null;
      playGainRef.current = null;
      void pCtx.close().catch(() => {});
    }
  }, [stopPcmPlayback]);

  const endCall = useCallback(() => {
    activeRef.current = false;
    if (abortRef.current) {
      abortRef.current.abort();
      abortRef.current = null;
    }
    if (durationTimerRef.current !== null) {
      window.clearInterval(durationTimerRef.current);
      durationTimerRef.current = null;
    }
    if (actionToastTimerRef.current !== null) {
      window.clearTimeout(actionToastTimerRef.current);
      actionToastTimerRef.current = null;
    }
    clearTimers();
    stopRecognition();
    cancelSpeechSynthesis();
    cleanupGeminiResources();

    setActive(false);
    setMinimized(false);
    updatePhase("idle");
    setMuted(false);
    mutedRef.current = false;
    setAudioLevel(0);
    setDurationSec(0);
    setUserCaption("");
    setAiCaption("");
    setStatusNote("");
    setLastActionLabel(null);
    setChoices([]);
    setError(null);
  }, [cancelSpeechSynthesis, cleanupGeminiResources, clearTimers, stopRecognition, updatePhase]);

  // Ref holder for mutual recursion between fallback listen <-> send <-> speak
  const startFallbackListenRef = useRef<() => void>(() => {});
  const sendFallbackTurnRef = useRef<(text: string) => void>(() => {});

  const speakChunksFallback = useCallback(
    (rawText: string) => {
      if (!activeRef.current) return;

      if (speakerMutedRef.current || typeof window === "undefined" || !("speechSynthesis" in window)) {
        updatePhase("listening");
        setAudioLevel(0);
        setStatusNote(mutedRef.current ? "Mic đang tắt" : "Đang nghe bạn…");
        if (!mutedRef.current) {
          resumeTimerRef.current = window.setTimeout(() => startFallbackListenRef.current(), RESUME_LISTEN_DELAY_MS);
        }
        return;
      }

      cancelSpeechSynthesis();
      const spokenText = formatTextForSpeech(rawText);
      const chunks = splitSpeechChunks(spokenText);
      if (chunks.length === 0) {
        if (!mutedRef.current) {
          resumeTimerRef.current = window.setTimeout(() => startFallbackListenRef.current(), RESUME_LISTEN_DELAY_MS);
        } else {
          updatePhase("listening");
        }
        return;
      }

      const myGen = speechGenRef.current;
      speechQueueRef.current = chunks;
      updatePhase("speaking");
      setStatusNote("SH đang trả lời… (chạm quả cầu để ngắt lời)");

      if (speakingPulseTimerRef.current !== null) {
        window.clearInterval(speakingPulseTimerRef.current);
      }
      speakingPulseTimerRef.current = window.setInterval(() => {
        if (phaseRef.current !== "speaking") return;
        setAudioLevel(0.32 + Math.random() * 0.42);
      }, 120);

      const speakNext = () => {
        if (!activeRef.current || myGen !== speechGenRef.current) return;
        const nextChunk = speechQueueRef.current.shift();
        if (!nextChunk) {
          activeUtteranceRef.current = null;
          if (speakingPulseTimerRef.current !== null) {
            window.clearInterval(speakingPulseTimerRef.current);
            speakingPulseTimerRef.current = null;
          }
          setAudioLevel(0);
          if (!mutedRef.current) {
            setStatusNote("Đang nghe bạn…");
            resumeTimerRef.current = window.setTimeout(
              () => startFallbackListenRef.current(),
              RESUME_LISTEN_DELAY_MS,
            );
          } else {
            updatePhase("listening");
            setStatusNote("Mic đang tắt");
          }
          return;
        }

        const utterance = new SpeechSynthesisUtterance(nextChunk);
        utterance.lang = "vi-VN";
        utterance.rate = 1.02;
        utterance.pitch = 1.02;

        const voice = cachedVoiceRef.current ?? pickBestVietnameseVoice(window.speechSynthesis.getVoices());
        if (voice) {
          cachedVoiceRef.current = voice;
          utterance.voice = voice;
        }

        utterance.onend = () => {
          if (myGen !== speechGenRef.current) return;
          speakNext();
        };
        utterance.onerror = () => {
          if (myGen !== speechGenRef.current) return;
          speakNext();
        };

        // Keep ref so Chromium does not GC the utterance mid-playback
        activeUtteranceRef.current = utterance;
        try {
          window.speechSynthesis.speak(utterance);
        } catch {
          speakNext();
        }
      };

      speakNext();
    },
    [cancelSpeechSynthesis, updatePhase],
  );

  const sendFallbackTurn = useCallback(
    async (rawText: string) => {
      const text = rawText.trim();
      if (!text || !activeRef.current) return;

      stopRecognition();
      cancelSpeechSynthesis();
      setUserCaption(text);
      setAiCaption("");
      setChoices([]);
      updatePhase("thinking");
      setAudioLevel(0.18);
      setStatusNote("SH đang xử lý…");

      if (abortRef.current) {
        abortRef.current.abort();
      }
      const controller = new AbortController();
      abortRef.current = controller;

      try {
        const payload: ShAgentChatRequest = {
          message: text,
          inputMode: "voice",
          clientNowIso: formatLocalIso(new Date()),
          pageContext: pageContextRef.current,
          history: getHistoryRef.current(),
        };

        const { data } = await api.post<ApiResponse<ShAgentChatResponse>>(
          "/ai/chat",
          payload,
          { signal: controller.signal },
        );

        if (!activeRef.current || controller.signal.aborted) return;

        const res = data.data;
        const invalidate =
          res.action?.intent === "toggle_todo" ||
          Boolean(res.toolsUsed?.includes("set_todos_completion"));

        setAiCaption(res.reply);
        setChoices(res.choices ?? []);

        onCommitTurnRef.current({
          userText: text,
          aiText: res.reply,
          source: res.source,
          refused: res.refused,
          action: res.action,
          choices: res.choices ?? [],
          toolsUsed: res.toolsUsed,
        });

        if (res.action && res.action.type !== "none") {
          onUiActionRef.current(
            res.action,
            text,
            res.source === "gemini" ? "gemini" : "fallback",
            invalidate,
          );
          flashActionLabel(extractActionLabel(res.action));
        } else if (invalidate) {
          onUiActionRef.current(
            { type: "none", intent: "toggle_todo", missingFields: [] },
            text,
            res.source === "gemini" ? "gemini" : "fallback",
            true,
          );
        }

        speakChunksFallback(res.reply);
      } catch (err: unknown) {
        if (!activeRef.current || controller.signal.aborted) return;
        const errMsg = extractApiError(err, "Không kết nối được với SH lúc này.");
        setAiCaption(errMsg);
        speakChunksFallback(errMsg);
      }
    },
    [cancelSpeechSynthesis, flashActionLabel, speakChunksFallback, stopRecognition, updatePhase],
  );

  useEffect(() => {
    sendFallbackTurnRef.current = (text: string) => {
      void sendFallbackTurn(text);
    };
  }, [sendFallbackTurn]);

  const startFallbackListen = useCallback(() => {
    if (!activeRef.current || modeRef.current !== "handsfree-fallback") return;
    if (mutedRef.current) {
      updatePhase("listening");
      setAudioLevel(0);
      setStatusNote("Mic đang tắt");
      return;
    }

    const Ctor = getSpeechRecognitionCtor();
    if (!Ctor) {
      setError("Trình duyệt không hỗ trợ nhận diện giọng nói. Bạn hãy dùng Chrome hoặc Edge.");
      updatePhase("error");
      return;
    }

    stopRecognition();
    updatePhase("listening");
    setStatusNote("Đang nghe bạn…");
    setAudioLevel(0.12);

    const rec = new Ctor();
    rec.lang = "vi-VN";
    rec.continuous = true;
    rec.interimResults = true;
    rec.maxAlternatives = 1;

    rec.onstart = () => {
      if (activeRef.current && phaseRef.current === "listening") {
        setStatusNote("Đang nghe bạn…");
      }
    };

    rec.onresult = (event) => {
      if (!activeRef.current || mutedRef.current) return;
      let merged = "";
      for (let i = 0; i < event.results.length; i += 1) {
        const piece = event.results[i]?.[0]?.transcript ?? "";
        if (piece) merged += `${piece} `;
      }
      const cleaned = merged.trim();
      if (!cleaned) return;

      recognitionBufferRef.current = cleaned;
      setUserCaption(cleaned);
      setAudioLevel(0.55 + Math.random() * 0.35);

      if (silenceTimerRef.current !== null) {
        window.clearTimeout(silenceTimerRef.current);
      }
      silenceTimerRef.current = window.setTimeout(() => {
        silenceTimerRef.current = null;
        const spoken = recognitionBufferRef.current.trim();
        if (spoken && activeRef.current && !mutedRef.current) {
          sendFallbackTurnRef.current(spoken);
        }
      }, SILENCE_COMMIT_MS);
    };

    rec.onerror = (event) => {
      if (!activeRef.current || recognitionRef.current !== rec) return;
      if (event.error === "aborted" || event.error === "no-speech") return;

      if (event.error === "not-allowed" || event.error === "service-not-allowed") {
        setError("Chưa được cấp quyền micro. Vui lòng bật quyền microphone để gọi SH.");
        updatePhase("error");
        return;
      }
      if (event.error === "audio-capture") {
        setError("Không tìm thấy microphone trên thiết bị của bạn.");
        updatePhase("error");
        return;
      }
      setStatusNote(`Tín hiệu micro gián đoạn (${event.error}), đang nghe lại…`);
    };

    rec.onend = () => {
      if (recognitionRef.current !== rec) return;
      recognitionRef.current = null;

      if (!activeRef.current || modeRef.current !== "handsfree-fallback") return;

      const buffered = recognitionBufferRef.current.trim();
      if (buffered && !mutedRef.current && phaseRef.current === "listening") {
        if (silenceTimerRef.current !== null) {
          window.clearTimeout(silenceTimerRef.current);
          silenceTimerRef.current = null;
        }
        sendFallbackTurnRef.current(buffered);
        return;
      }

      if (!mutedRef.current && phaseRef.current === "listening") {
        resumeTimerRef.current = window.setTimeout(() => {
          startFallbackListenRef.current();
        }, 180);
      }
    };

    recognitionRef.current = rec;
    try {
      rec.start();
    } catch {
      recognitionRef.current = null;
      resumeTimerRef.current = window.setTimeout(() => {
        startFallbackListenRef.current();
      }, 350);
    }
  }, [stopRecognition, updatePhase]);

  useEffect(() => {
    startFallbackListenRef.current = startFallbackListen;
  }, [startFallbackListen]);

  const startHandsFreeFallback = useCallback(() => {
    if (!activeRef.current) return;
    cleanupGeminiResources();
    modeRef.current = "handsfree-fallback";
    setMode("handsfree-fallback");
    setError(null);
    setStatusNote("Đàm thoại 2 chiều đang hoạt động");
    startFallbackListen();
  }, [cleanupGeminiResources, startFallbackListen]);

  const schedulePcmChunk = useCallback(
    (base64: string, sampleRate: number) => {
      if (!activeRef.current || speakerMutedRef.current) return;
      const ctx = playCtxRef.current;
      const gain = playGainRef.current;
      if (!ctx || !gain) return;

      if (ctx.state === "suspended") {
        void ctx.resume().catch(() => {});
      }

      const { samples, rms } = pcm16Base64ToFloat32(base64);
      if (samples.length === 0) return;

      const buffer = ctx.createBuffer(1, samples.length, sampleRate);
      buffer.getChannelData(0).set(samples);

      const source = ctx.createBufferSource();
      source.buffer = buffer;
      source.connect(gain);

      const now = ctx.currentTime;
      const startAt = Math.max(now + 0.015, nextPlayTimeRef.current);
      nextPlayTimeRef.current = startAt + buffer.duration;

      activeSourcesRef.current.add(source);
      source.onended = () => {
        activeSourcesRef.current.delete(source);
        if (activeSourcesRef.current.size === 0 && phaseRef.current === "speaking") {
          updatePhase("listening");
          setAudioLevel(0.08);
          setStatusNote(mutedRef.current ? "Mic đang tắt" : "Đang nghe bạn…");
        }
      };

      updatePhase("speaking");
      setAudioLevel(Math.max(0.22, rms));
      source.start(startAt);
    },
    [updatePhase],
  );

  const attachMicCaptureToWs = useCallback(async (ws: WebSocket) => {
    const stream = await navigator.mediaDevices.getUserMedia({
      audio: {
        echoCancellation: true,
        noiseSuppression: true,
        autoGainControl: true,
        channelCount: 1,
      },
    });

    if (!activeRef.current || wsRef.current !== ws) {
      stream.getTracks().forEach((t) => t.stop());
      return;
    }

    micStreamRef.current = stream;
    const captureCtx = new AudioContext();
    captureCtxRef.current = captureCtx;
    if (captureCtx.state === "suspended") {
      await captureCtx.resume().catch(() => {});
    }

    const source = captureCtx.createMediaStreamSource(stream);
    const sendPcmFrame = (frame: Float32Array) => {
      if (!activeRef.current || !wsReadyRef.current || ws.readyState !== WebSocket.OPEN) return;
      if (mutedRef.current) return;

      const { base64, rms } = float32ToPcm16Base64(frame, captureCtx.sampleRate, 16000);
      if (phaseRef.current === "listening") {
        setAudioLevel(rms);
      }
      ws.send(JSON.stringify({ type: "audio", data: base64 }));
    };

    if (captureCtx.audioWorklet) {
      const workletUrl = createMicWorkletBlobUrl();
      workletBlobUrlRef.current = workletUrl;
      await captureCtx.audioWorklet.addModule(workletUrl);
      if (!activeRef.current || wsRef.current !== ws) return;

      const workletNode = new AudioWorkletNode(captureCtx, "sh-pcm-capture-processor");
      workletNode.port.onmessage = (event: MessageEvent<Float32Array>) => {
        if (event.data instanceof Float32Array) {
          sendPcmFrame(event.data);
        }
      };
      source.connect(workletNode);
      workletNodeRef.current = workletNode;
    } else {
      const scriptNode = captureCtx.createScriptProcessor(4096, 1, 1);
      scriptNode.onaudioprocess = (event) => {
        sendPcmFrame(new Float32Array(event.inputBuffer.getChannelData(0)));
      };
      source.connect(scriptNode);
      scriptNode.connect(captureCtx.destination);
      scriptNodeRef.current = scriptNode;
    }
  }, []);

  const connectGeminiLive = useCallback(
    async (ticket: string) => {
      modeRef.current = "gemini-live";
      setMode("gemini-live");
      setStatusNote("Đang kết nối Gemini Live…");

      const wsUrl = buildLiveWebSocketUrl(ticket);
      const ws = new WebSocket(wsUrl);
      wsRef.current = ws;
      wsReadyRef.current = false;

      let settledReady = false;
      let switchedToFallback = false;

      const fallbackOnce = () => {
        if (switchedToFallback || !activeRef.current) return;
        switchedToFallback = true;
        startHandsFreeFallback();
      };

      ws.onopen = () => {
        if (!activeRef.current || wsRef.current !== ws) {
          ws.close();
          return;
        }
        ws.send(
          JSON.stringify({
            type: "init",
            pageContext: pageContextRef.current,
            clientNowIso: formatLocalIso(new Date()),
          }),
        );
      };

      ws.onmessage = (event: MessageEvent<string>) => {
        if (!activeRef.current || wsRef.current !== ws) return;
        let msg: IncomingLiveMessage;
        try {
          msg = JSON.parse(String(event.data)) as IncomingLiveMessage;
        } catch {
          return;
        }

        switch (msg.type) {
          case "fallback":
            fallbackOnce();
            break;

          case "ready":
            settledReady = true;
            wsReadyRef.current = true;
            lastUserTurnRef.current = "";
            lastAiTurnRef.current = "";
            lastTurnActionRef.current = null;
            lastTurnChoicesRef.current = [];
            updatePhase("listening");
            setStatusNote("Gemini Live đã sẵn sàng · Đang nghe bạn…");
            void attachMicCaptureToWs(ws).catch(() => {
              if (!activeRef.current) return;
              setError("Không truy cập được microphone. Vui lòng kiểm tra quyền micro.");
              updatePhase("error");
            });
            break;

          case "audio":
            if (msg.data) {
              const rateMatch = msg.mimeType?.match(/rate=(\d+)/i);
              const sampleRate = rateMatch ? Number(rateMatch[1]) : 24000;
              schedulePcmChunk(msg.data, Number.isFinite(sampleRate) ? sampleRate : 24000);
            }
            break;

          case "transcript":
            if (msg.role === "user" && msg.text) {
              lastUserTurnRef.current += msg.text;
              setUserCaption(lastUserTurnRef.current.trim());
            } else if (msg.role === "ai" && msg.text) {
              lastAiTurnRef.current += msg.text;
              setAiCaption(lastAiTurnRef.current.trim());
            }
            break;

          case "interrupted":
            stopPcmPlayback();
            lastAiTurnRef.current = "";
            updatePhase("listening");
            setAudioLevel(0.1);
            setStatusNote("Đang nghe bạn…");
            break;

          case "tool_status":
            if (phaseRef.current !== "speaking") {
              updatePhase("thinking");
            }
            setStatusNote("SH đang tra cứu & thao tác trên SharedNote…");
            break;

          case "ui_action": {
            const normalized = normalizeUiAction(msg.action);
            if (normalized) {
              lastTurnActionRef.current = normalized;
              onUiActionRef.current(
                normalized,
                lastUserTurnRef.current.trim(),
                "gemini",
                Boolean(msg.invalidateQueries),
              );
              flashActionLabel(extractActionLabel(normalized));
            }
            break;
          }

          case "choices":
            if (msg.choices && msg.choices.length > 0) {
              lastTurnChoicesRef.current = msg.choices;
              setChoices(msg.choices);
            }
            break;

          case "turn_complete": {
            const uText = (msg.finalUserText ?? lastUserTurnRef.current).trim();
            const aText = (msg.finalAiText ?? lastAiTurnRef.current).trim();
            if (uText || aText) {
              onCommitTurnRef.current({
                userText: uText || "(Giọng nói)",
                aiText: aText || "Mình đã thực hiện xong yêu cầu của bạn.",
                source: "gemini",
                action: lastTurnActionRef.current,
                choices: lastTurnChoicesRef.current,
              });
            }
            lastUserTurnRef.current = "";
            lastAiTurnRef.current = "";
            lastTurnActionRef.current = null;
            lastTurnChoicesRef.current = [];
            if (activeSourcesRef.current.size === 0) {
              updatePhase("listening");
              setAudioLevel(0.08);
              setStatusNote(mutedRef.current ? "Mic đang tắt" : "Đang nghe bạn…");
            }
            break;
          }

          case "notice":
            if (msg.message) setStatusNote(msg.message);
            break;

          case "error":
            if (msg.message) setStatusNote(msg.message);
            break;

          case "closed":
            if (!settledReady) {
              fallbackOnce();
            } else if (activeRef.current) {
              setStatusNote("Phiên Gemini Live đã kết thúc, chuyển sang chế độ 2 chiều nội bộ.");
              startHandsFreeFallback();
            }
            break;
        }
      };

      ws.onerror = () => {
        if (!settledReady) {
          fallbackOnce();
        }
      };

      ws.onclose = () => {
        if (wsRef.current !== ws) return;
        if (!settledReady && activeRef.current) {
          fallbackOnce();
        }
      };
    },
    [attachMicCaptureToWs, flashActionLabel, schedulePcmChunk, startHandsFreeFallback, stopPcmPlayback, updatePhase],
  );

  const startCall = useCallback(async () => {
    if (activeRef.current) return;

    activeRef.current = true;
    setActive(true);
    setMinimized(false);
    setError(null);
    setChoices([]);
    setUserCaption("");
    setAiCaption("");
    setLastActionLabel(null);
    setDurationSec(0);
    setMuted(false);
    mutedRef.current = false;
    updatePhase("connecting");
    setStatusNote("Đang mở cuộc gọi với SH…");

    // Create & unlock AudioContext directly inside user click gesture
    try {
      const pCtx = new AudioContext({ sampleRate: 24000 });
      const gain = pCtx.createGain();
      gain.gain.value = speakerMutedRef.current ? 0 : 1;
      gain.connect(pCtx.destination);
      playCtxRef.current = pCtx;
      playGainRef.current = gain;
      nextPlayTimeRef.current = pCtx.currentTime;
      if (pCtx.state === "suspended") {
        void pCtx.resume().catch(() => {});
      }
    } catch {
      // Non-fatal: fallback TTS will still work
    }

    if (durationTimerRef.current !== null) {
      window.clearInterval(durationTimerRef.current);
    }
    durationTimerRef.current = window.setInterval(() => {
      setDurationSec((prev) => prev + 1);
    }, 1000);

    try {
      const { data } = await api.post<ApiResponse<ShLiveTicketResponse>>("/ai/live-ticket", {
        voiceName: voiceNameRef.current,
      });

      if (!activeRef.current) return;

      const ticketRes = data.data;
      if (ticketRes.liveAvailable && ticketRes.ticket) {
        await connectGeminiLive(ticketRes.ticket);
      } else {
        startHandsFreeFallback();
      }
    } catch {
      if (!activeRef.current) return;
      startHandsFreeFallback();
    }
  }, [connectGeminiLive, startHandsFreeFallback, updatePhase]);

  const toggleMute = useCallback(() => {
    const nextMuted = !mutedRef.current;
    mutedRef.current = nextMuted;
    setMuted(nextMuted);

    if (modeRef.current === "gemini-live") {
      if (nextMuted && wsRef.current?.readyState === WebSocket.OPEN && wsReadyRef.current) {
        wsRef.current.send(JSON.stringify({ type: "audio_end" }));
      }
      setStatusNote(nextMuted ? "Mic đang tắt" : "Đang nghe bạn…");
      if (nextMuted) setAudioLevel(0);
    } else {
      if (nextMuted) {
        stopRecognition();
        setAudioLevel(0);
        setStatusNote("Mic đang tắt");
      } else if (phaseRef.current !== "thinking" && phaseRef.current !== "speaking") {
        startFallbackListen();
      }
    }
  }, [startFallbackListen, stopRecognition]);

  const toggleSpeakerMute = useCallback(() => {
    const next = !speakerMutedRef.current;
    speakerMutedRef.current = next;
    setSpeakerMuted(next);

    if (playGainRef.current && playCtxRef.current) {
      playGainRef.current.gain.setValueAtTime(next ? 0 : 1, playCtxRef.current.currentTime);
    }
    if (next && modeRef.current === "handsfree-fallback") {
      cancelSpeechSynthesis();
      if (!mutedRef.current && activeRef.current) {
        startFallbackListen();
      }
    }
  }, [cancelSpeechSynthesis, startFallbackListen]);

  const interruptSpeaking = useCallback(() => {
    if (!activeRef.current) return;
    if (modeRef.current === "gemini-live") {
      stopPcmPlayback();
      updatePhase("listening");
      setAudioLevel(0.1);
      setStatusNote(mutedRef.current ? "Mic đang tắt" : "Đang nghe bạn…");
    } else {
      cancelSpeechSynthesis();
      if (!mutedRef.current) {
        startFallbackListen();
      } else {
        updatePhase("listening");
      }
    }
  }, [cancelSpeechSynthesis, startFallbackListen, stopPcmPlayback, updatePhase]);

  const sendChoice = useCallback(
    (replyText: string) => {
      if (!activeRef.current || !replyText.trim()) return;
      setChoices([]);
      if (modeRef.current === "gemini-live" && wsRef.current?.readyState === WebSocket.OPEN && wsReadyRef.current) {
        lastUserTurnRef.current = replyText.trim();
        setUserCaption(replyText.trim());
        wsRef.current.send(JSON.stringify({ type: "text", text: replyText.trim() }));
        updatePhase("thinking");
        setStatusNote("SH đang xử lý…");
      } else {
        void sendFallbackTurn(replyText.trim());
      }
    },
    [sendFallbackTurn, updatePhase],
  );

  const setVoiceName = useCallback((nextVoice: ShLiveVoiceOption) => {
    voiceNameRef.current = nextVoice;
    setVoiceNameState(nextVoice);
    try {
      localStorage.setItem(VOICE_STORAGE_KEY, nextVoice);
    } catch {
      // Ignore storage errors
    }
  }, []);

  // Push live pageContext updates whenever user navigates during an active Gemini Live session
  useEffect(() => {
    if (!active || mode !== "gemini-live") return;
    if (!wsReadyRef.current || wsRef.current?.readyState !== WebSocket.OPEN) return;

    wsRef.current.send(
      JSON.stringify({
        type: "page_context",
        pageContext,
        clientNowIso: formatLocalIso(new Date()),
      }),
    );
  }, [active, mode, pageContext]);

  // Full cleanup on unmount
  useEffect(() => {
    return () => {
      activeRef.current = false;
      if (abortRef.current) abortRef.current.abort();
      if (durationTimerRef.current !== null) window.clearInterval(durationTimerRef.current);
      if (actionToastTimerRef.current !== null) window.clearTimeout(actionToastTimerRef.current);
      clearTimers();
      stopRecognition();
      cancelSpeechSynthesis();
      cleanupGeminiResources();
    };
  }, [cancelSpeechSynthesis, cleanupGeminiResources, clearTimers, stopRecognition]);

  return {
    active,
    minimized,
    setMinimized,
    mode,
    phase,
    muted,
    speakerMuted,
    audioLevel,
    durationSec,
    userCaption,
    aiCaption,
    statusNote,
    lastActionLabel,
    choices,
    voiceName,
    setVoiceName,
    error,
    startCall,
    endCall,
    toggleMute,
    toggleSpeakerMute,
    interruptSpeaking,
    sendChoice,
  };
}
