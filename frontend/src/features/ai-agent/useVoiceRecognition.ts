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
  const finalRef = useRef("");
  const interimRef = useRef("");
  const errorRef = useRef<string | null>(null);
  const cancelledRef = useRef(false);
  const onCompleteRef = useRef<((finalText: string, errorMessage?: string | null) => void) | undefined>(options?.onComplete);

  useEffect(() => {
    onCompleteRef.current = options?.onComplete;
  }, [options?.onComplete]);

  useEffect(() => {
    return () => {
      if (recognitionRef.current) {
        cancelledRef.current = true;
        try {
          recognitionRef.current.abort();
        } catch {
          // Ignore cleanup errors on unmount
        }
        recognitionRef.current = null;
      }
    };
  }, []);

  const setTranscript = useCallback((value: string) => {
    finalRef.current = value;
    interimRef.current = "";
    setTranscriptState(value);
    setInterimTranscript("");
  }, []);

  const reset = useCallback(() => {
    finalRef.current = "";
    interimRef.current = "";
    setTranscriptState("");
    setInterimTranscript("");
    setError(null);
  }, []);

  const start = useCallback(() => {
    if (!ctor) {
      setError("Trình duyệt chưa hỗ trợ Web Speech API. Bạn có thể nhập lệnh văn bản bên dưới.");
      return;
    }

    if (recognitionRef.current) {
      try {
        cancelledRef.current = true;
        recognitionRef.current.abort();
      } catch {
        // Ignore abort error before restart
      }
      recognitionRef.current = null;
    }

    cancelledRef.current = false;
    finalRef.current = "";
    interimRef.current = "";
    errorRef.current = null;
    setTranscriptState("");
    setInterimTranscript("");
    setError(null);

    const recognition = new ctor();
    recognition.lang = "vi-VN";
    recognition.continuous = false;
    recognition.interimResults = true;
    recognition.maxAlternatives = 1;

    recognition.onstart = () => {
      setListening(true);
    };

    recognition.onresult = (event) => {
      let interim = "";
      let appendedFinal = "";
      for (let i = event.resultIndex; i < event.results.length; i += 1) {
        const result = event.results[i];
        const piece = result?.[0]?.transcript ?? "";
        if (!piece) continue;
        if (result.isFinal) {
          appendedFinal += `${piece} `;
        } else {
          interim += piece;
        }
      }

      if (appendedFinal) {
        const nextFinal = `${finalRef.current} ${appendedFinal}`.trim();
        finalRef.current = nextFinal;
        setTranscriptState(nextFinal);
      }

      const trimmedInterim = interim.trim();
      interimRef.current = trimmedInterim;
      setInterimTranscript(trimmedInterim);
    };

    recognition.onerror = (event) => {
      if (cancelledRef.current) return;
      if (event.error === "aborted") return;
      let msg: string;
      if (event.error === "not-allowed" || event.error === "service-not-allowed") {
        msg = "Chưa được cấp quyền microphone. Vui lòng cho phép micro hoặc nhập lệnh văn bản.";
      } else if (event.error === "no-speech") {
        msg = "Không nghe thấy giọng nói. Bấm lại orb để nói hoặc bấm biểu tượng phím.";
      } else {
        msg = `Lỗi ghi âm: ${event.error}`;
      }
      errorRef.current = msg;
      setError(msg);
    };

    recognition.onend = () => {
      recognitionRef.current = null;
      setListening(false);
      setInterimTranscript("");

      if (cancelledRef.current) {
        cancelledRef.current = false;
        return;
      }

      const combined = `${finalRef.current} ${interimRef.current}`.trim();
      finalRef.current = combined;
      interimRef.current = "";
      setTranscriptState(combined);
      onCompleteRef.current?.(combined, errorRef.current);
    };

    recognitionRef.current = recognition;
    try {
      recognition.start();
    } catch {
      recognitionRef.current = null;
      setListening(false);
      setError("Không thể khởi động microphone. Hãy thử lại.");
    }
  }, [ctor]);

  const stop = useCallback(() => {
    if (!recognitionRef.current) return;
    try {
      recognitionRef.current.stop();
    } catch {
      setListening(false);
    }
  }, []);

  const cancel = useCallback(() => {
    cancelledRef.current = true;
    finalRef.current = "";
    interimRef.current = "";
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
  }, []);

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
