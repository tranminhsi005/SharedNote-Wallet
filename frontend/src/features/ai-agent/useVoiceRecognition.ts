import { useCallback, useEffect, useRef, useState } from "react";

interface SpeechRecognitionAlternativeLike {
  transcript: string;
}

interface SpeechRecognitionResultLike {
  isFinal: boolean;
  length: number;
  [index: number]: SpeechRecognitionAlternativeLike;
}

interface SpeechRecognitionEventLike {
  resultIndex: number;
  results: {
    length: number;
    [index: number]: SpeechRecognitionResultLike;
  };
}

interface SpeechRecognitionErrorEventLike {
  error: string;
}

interface SpeechRecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((event: SpeechRecognitionEventLike) => void) | null;
  onerror: ((event: SpeechRecognitionErrorEventLike) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
  abort: () => void;
}

type SpeechRecognitionCtor = new () => SpeechRecognitionLike;

function getSpeechCtor(): SpeechRecognitionCtor | null {
  if (typeof window === "undefined") return null;
  const w = window as unknown as {
    SpeechRecognition?: SpeechRecognitionCtor;
    webkitSpeechRecognition?: SpeechRecognitionCtor;
  };
  return w.SpeechRecognition ?? w.webkitSpeechRecognition ?? null;
}

function mapSpeechError(code: string): string {
  switch (code) {
    case "not-allowed":
    case "service-not-allowed":
      return "Trình duyệt chưa được cấp quyền Micro. Hãy bật quyền Micro hoặc nhập trực tiếp bên dưới.";
    case "audio-capture":
      return "Không tìm thấy thiết bị Micro. Bạn vẫn có thể gõ câu lệnh vào ô văn bản.";
    case "no-speech":
      return "Chưa nghe rõ giọng nói. Vui lòng nói gần micro hơn rồi thử lại.";
    case "network":
      return "Lỗi mạng khi nhận diện giọng nói. Bạn có thể thử lại hoặc nhập trực tiếp.";
    default:
      return "Không thể ghi âm trên trình duyệt này. Vui lòng nhập văn bản trực tiếp.";
  }
}

export function useVoiceRecognition() {
  const ctor = getSpeechCtor();
  const supported = ctor !== null;

  const [listening, setListening] = useState(false);
  const [transcript, setTranscript] = useState("");
  const [interimTranscript, setInterimTranscript] = useState("");
  const [error, setError] = useState("");
  const recognitionRef = useRef<SpeechRecognitionLike | null>(null);

  const stop = useCallback(() => {
    try {
      recognitionRef.current?.stop();
    } catch {
      // Ignore stop errors if already ended
    }
    setListening(false);
  }, []);

  const reset = useCallback(() => {
    try {
      recognitionRef.current?.abort();
    } catch {
      // Ignore abort errors
    }
    recognitionRef.current = null;
    setListening(false);
    setTranscript("");
    setInterimTranscript("");
    setError("");
  }, []);

  const start = useCallback(() => {
    const SpeechCtor = getSpeechCtor();
    if (!SpeechCtor) {
      setError(
        "Trình duyệt không hỗ trợ Web Speech API. Bạn có thể gõ trực tiếp câu lệnh vào ô bên dưới.",
      );
      return;
    }

    try {
      recognitionRef.current?.abort();
    } catch {
      // Ignore prior instance cleanup errors
    }

    setError("");
    setInterimTranscript("");

    const recognition = new SpeechCtor();
    recognition.lang = "vi-VN";
    recognition.continuous = true;
    recognition.interimResults = true;

    recognition.onresult = (event) => {
      let finalAdded = "";
      let interim = "";
      for (let i = event.resultIndex; i < event.results.length; i++) {
        const res = event.results[i];
        const phrase = res[0]?.transcript ?? "";
        if (res.isFinal) {
          finalAdded += `${phrase} `;
        } else {
          interim += phrase;
        }
      }
      if (finalAdded.trim()) {
        setTranscript((prev) =>
          prev.trim() ? `${prev.trim()} ${finalAdded.trim()}` : finalAdded.trim(),
        );
      }
      setInterimTranscript(interim.trim());
    };

    recognition.onerror = (event) => {
      if (event.error === "aborted") return;
      setError(mapSpeechError(event.error));
      setListening(false);
    };

    recognition.onend = () => {
      setListening(false);
      setInterimTranscript("");
    };

    recognitionRef.current = recognition;
    try {
      recognition.start();
      setListening(true);
    } catch {
      setError("Không thể khởi động Micro. Vui lòng thử lại.");
      setListening(false);
    }
  }, []);

  useEffect(() => {
    return () => {
      try {
        recognitionRef.current?.abort();
      } catch {
        // Ignore cleanup errors
      }
    };
  }, []);

  return {
    supported,
    listening,
    transcript,
    interimTranscript,
    error,
    start,
    stop,
    reset,
    setTranscript,
  };
}
