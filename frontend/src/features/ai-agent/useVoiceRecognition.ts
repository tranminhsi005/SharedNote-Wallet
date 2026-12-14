import { useCallback, useEffect, useRef, useState } from "react";

interface SpeechRecognitionAlternativeLike {
  transcript: string;
  confidence: number;
}

interface SpeechRecognitionResultLike {
  isFinal: boolean;
  length: number;
  [index: number]: SpeechRecognitionAlternativeLike;
}

interface SpeechRecognitionResultListLike {
  length: number;
  [index: number]: SpeechRecognitionResultLike;
}

interface SpeechRecognitionEventLike {
  resultIndex: number;
  results: SpeechRecognitionResultListLike;
}

interface SpeechRecognitionErrorEventLike {
  error: string;
  message?: string;
}

interface SpeechRecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  maxAlternatives: number;
  onstart: (() => void) | null;
  onresult: ((event: SpeechRecognitionEventLike) => void) | null;
  onerror: ((event: SpeechRecognitionErrorEventLike) => void) | null;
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

function joinParts(...parts: string[]): string {
  return parts
    .map((p) => p.trim())
    .filter(Boolean)
    .join(" ")
    .trim();
}

export interface UseVoiceRecognitionOptions {
  onComplete?: (finalText: string, errorMessage?: string | null) => void;
}

export function useVoiceRecognition(options?: UseVoiceRecognitionOptions) {
  const ctor = getSpeechRecognitionCtor();
  const [listening, setListening] = useState(false);
  const [transcript, setTranscriptState] = useState("");
  const [interimTranscript, setInterimTranscript] = useState("");
  const [error, setError] = useState<string | null>(null);

  const recognitionRef = useRef<SpeechRecognitionLike | null>(null);
  const isActiveRef = useRef(false);
  const manualStopRef = useRef(false);
  const committedRef = useRef("");
  const sessionFinalRef = useRef("");
  const interimRef = useRef("");
  const errorRef = useRef<string | null>(null);
  const cancelledRef = useRef(false);
  const restartTimerRef = useRef<number | null>(null);
  const onCompleteRef = useRef<((finalText: string, errorMessage?: string | null) => void) | undefined>(
    options?.onComplete,
  );

  useEffect(() => {
    onCompleteRef.current = options?.onComplete;
  }, [options?.onComplete]);

  const clearRestartTimer = useCallback(() => {
    if (restartTimerRef.current !== null) {
      window.clearTimeout(restartTimerRef.current);
      restartTimerRef.current = null;
    }
  }, []);

  useEffect(() => {
    return () => {
      clearRestartTimer();
      isActiveRef.current = false;
      manualStopRef.current = false;
      cancelledRef.current = true;
      if (recognitionRef.current) {
        try {
          recognitionRef.current.abort();
        } catch {
          // Ignore cleanup errors on unmount
        }
        recognitionRef.current = null;
      }
    };
  }, [clearRestartTimer]);

  const launchSession = useCallback(() => {
    if (!ctor || !isActiveRef.current) return;

    sessionFinalRef.current = "";
    interimRef.current = "";

    const recognition = new ctor();
    recognition.lang = "vi-VN";
    recognition.continuous = true;
    recognition.interimResults = true;
    recognition.maxAlternatives = 1;

    recognition.onstart = () => {
      if (isActiveRef.current) {
        setListening(true);
      }
    };

    recognition.onresult = (event) => {
      let sessionFinal = "";
      let interim = "";

      for (let i = 0; i < event.results.length; i += 1) {
        const result = event.results[i];
        const piece = result?.[0]?.transcript ?? "";
        if (!piece) continue;
        if (result.isFinal) {
          sessionFinal += `${piece} `;
        } else {
          interim += `${piece} `;
        }
      }

      sessionFinalRef.current = sessionFinal.trim();
      interimRef.current = interim.trim();

      setTranscriptState(joinParts(committedRef.current, sessionFinalRef.current));
      setInterimTranscript(interimRef.current);
    };

    recognition.onerror = (event) => {
      if (cancelledRef.current) return;
      if (event.error === "aborted") return;

      // Ignore transient silence so pausing mid-sentence does not abort recording
      if (event.error === "no-speech" && isActiveRef.current) {
        return;
      }

      let msg: string;
      if (event.error === "not-allowed" || event.error === "service-not-allowed") {
        msg = "Chưa được cấp quyền microphone. Vui lòng cho phép micro hoặc nhập lệnh văn bản.";
      } else if (event.error === "audio-capture") {
        msg = "Không tìm thấy thiết bị microphone. Hãy kiểm tra micro hoặc nhập lệnh văn bản.";
      } else if (event.error === "no-speech") {
        msg = "Không nghe thấy giọng nói. Bấm lại nút tròn để nói hoặc chuyển sang phím.";
      } else {
        msg = `Lỗi ghi âm: ${event.error}`;
      }

      clearRestartTimer();
      isActiveRef.current = false;
      manualStopRef.current = false;
      errorRef.current = msg;
      setError(msg);
      setListening(false);
      setInterimTranscript("");

      try {
        recognition.abort();
      } catch {
        // Ignore abort error after fatal mic failure
      }
      recognitionRef.current = null;
      onCompleteRef.current?.("", msg);
    };

    recognition.onend = () => {
      recognitionRef.current = null;

      if (cancelledRef.current) {
        cancelledRef.current = false;
        setListening(false);
        return;
      }

      const merged = joinParts(committedRef.current, sessionFinalRef.current, interimRef.current);
      committedRef.current = merged;
      sessionFinalRef.current = "";
      interimRef.current = "";
      setTranscriptState(merged);
      setInterimTranscript("");

      if (manualStopRef.current) {
        manualStopRef.current = false;
        isActiveRef.current = false;
        setListening(false);
        onCompleteRef.current?.(merged, errorRef.current);
        return;
      }

      if (isActiveRef.current) {
        setListening(true);
        clearRestartTimer();
        restartTimerRef.current = window.setTimeout(() => {
          restartTimerRef.current = null;
          launchSession();
        }, 120);
      } else {
        setListening(false);
      }
    };

    recognitionRef.current = recognition;
    try {
      recognition.start();
    } catch {
      recognitionRef.current = null;
      isActiveRef.current = false;
      manualStopRef.current = false;
      setListening(false);
      const msg = "Không thể khởi động microphone. Hãy thử lại.";
      errorRef.current = msg;
      setError(msg);
      onCompleteRef.current?.("", msg);
    }
  }, [clearRestartTimer, ctor]);

  const setTranscript = useCallback((value: string) => {
    committedRef.current = value;
    sessionFinalRef.current = "";
    interimRef.current = "";
    setTranscriptState(value);
    setInterimTranscript("");
  }, []);

  const reset = useCallback(() => {
    committedRef.current = "";
    sessionFinalRef.current = "";
    interimRef.current = "";
    errorRef.current = null;
    setTranscriptState("");
    setInterimTranscript("");
    setError(null);
  }, []);

  const start = useCallback(() => {
    if (!ctor) {
      setError("Trình duyệt chưa hỗ trợ Web Speech API. Bạn có thể nhập lệnh văn bản bên dưới.");
      return;
    }

    clearRestartTimer();
    if (recognitionRef.current) {
      cancelledRef.current = true;
      try {
        recognitionRef.current.abort();
      } catch {
        // Ignore abort before restarting cleanly
      }
      recognitionRef.current = null;
    }

    cancelledRef.current = false;
    manualStopRef.current = false;
    isActiveRef.current = true;
    committedRef.current = "";
    sessionFinalRef.current = "";
    interimRef.current = "";
    errorRef.current = null;
    setTranscriptState("");
    setInterimTranscript("");
    setError(null);
    setListening(true);

    launchSession();
  }, [clearRestartTimer, ctor, launchSession]);

  const stop = useCallback(() => {
    clearRestartTimer();
    isActiveRef.current = false;
    manualStopRef.current = true;

    if (recognitionRef.current) {
      try {
        recognitionRef.current.stop();
        return;
      } catch {
        // Fall through to immediate completion if stop throws
      }
    }

    const finalText = joinParts(committedRef.current, sessionFinalRef.current, interimRef.current);
    committedRef.current = finalText;
    sessionFinalRef.current = "";
    interimRef.current = "";
    manualStopRef.current = false;
    setTranscriptState(finalText);
    setInterimTranscript("");
    setListening(false);
    onCompleteRef.current?.(finalText, errorRef.current);
  }, [clearRestartTimer]);

  const cancel = useCallback(() => {
    clearRestartTimer();
    isActiveRef.current = false;
    manualStopRef.current = false;
    cancelledRef.current = true;
    committedRef.current = "";
    sessionFinalRef.current = "";
    interimRef.current = "";
    errorRef.current = null;
    setTranscriptState("");
    setInterimTranscript("");
    setError(null);
    if (recognitionRef.current) {
      try {
        recognitionRef.current.abort();
      } catch {
        // Ignore abort errors
      }
      recognitionRef.current = null;
    }
    setListening(false);
  }, [clearRestartTimer]);

  return {
    supported: Boolean(ctor),
    listening,
    transcript,
    interimTranscript,
    error,
    start,
    stop,
    cancel,
    reset,
    setTranscript,
  };
}
