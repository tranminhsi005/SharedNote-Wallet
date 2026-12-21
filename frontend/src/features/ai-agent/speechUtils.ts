import { api } from "../../lib/apiClient";

const INTERNAL_ROUTE_RE =
  /`?\/(?:dashboard(?:\?tab=reports)?|notes(?:\/trash|\/[0-9a-fA-F-]{36})?|todos|wallets(?:\/[0-9a-fA-F-]{36}(?:\/settings(?:\?tab=(?:members|transfers|audit))?)?)?|notifications|profile)`?/gi;
const UUID_RE = /\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b/g;

export function formatLocalIso(date: Date = new Date()): string {
  const pad = (n: number) => String(Math.floor(Math.abs(n))).padStart(2, "0");
  const offsetMinutes = -date.getTimezoneOffset();
  const sign = offsetMinutes >= 0 ? "+" : "-";
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}${sign}${pad(offsetMinutes / 60)}:${pad(offsetMinutes % 60)}`;
}

export function formatCallDuration(totalSeconds: number): string {
  const safe = Math.max(0, Math.floor(totalSeconds));
  const mins = Math.floor(safe / 60);
  const secs = safe % 60;
  return `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
}

export function formatTextForSpeech(text: string): string {
  if (!text) return "";
  return text
    .replace(INTERNAL_ROUTE_RE, "")
    .replace(UUID_RE, "")
    .replace(/```[\s\S]*?```/g, " ")
    .replace(/\*\*([^*]+)\*\*/g, "$1")
    .replace(/`([^`]+)`/g, "$1")
    .replace(/^\s*[-*•+]\s+/gm, "")
    .replace(/(\d)\s*đ\b/gi, "$1 đồng")
    .replace(/[·—–]/g, ", ")
    .replace(/\[\s*([^\]]+)\s*\]/g, "$1")
    .replace(/\(\s*\)/g, "")
    .replace(/\n+/g, ". ")
    .replace(/\s{2,}/g, " ")
    .replace(/\.\s*\./g, ".")
    .replace(/\s+([.,!?;:])/g, "$1")
    .trim();
}

export function splitSpeechChunks(text: string, maxLen = 150): string[] {
  const cleaned = text.trim();
  if (!cleaned) return [];
  if (cleaned.length <= maxLen) return [cleaned];

  const sentences = cleaned.split(/(?<=[.!?])\s+/);
  const chunks: string[] = [];
  let current = "";

  const pushSlice = (segment: string) => {
    const trimmed = segment.trim();
    if (!trimmed) return;
    if (trimmed.length <= maxLen) {
      chunks.push(trimmed);
      return;
    }

    const clauses = trimmed.split(/(?<=[,;:])\s+/);
    let buf = "";
    for (const clause of clauses) {
      if (!buf) {
        buf = clause;
      } else if (`${buf} ${clause}`.length <= maxLen) {
        buf = `${buf} ${clause}`;
      } else {
        chunks.push(buf.trim());
        buf = clause;
      }
    }
    if (buf.trim()) {
      chunks.push(buf.trim());
    }
  };

  for (const sentence of sentences) {
    const s = sentence.trim();
    if (!s) continue;
    if (!current) {
      if (s.length > maxLen) {
        pushSlice(s);
      } else {
        current = s;
      }
    } else if (`${current} ${s}`.length <= maxLen) {
      current = `${current} ${s}`;
    } else {
      chunks.push(current);
      if (s.length > maxLen) {
        pushSlice(s);
        current = "";
      } else {
        current = s;
      }
    }
  }

  if (current) {
    chunks.push(current);
  }

  return chunks;
}

export function pickBestVietnameseVoice(voices: SpeechSynthesisVoice[]): SpeechSynthesisVoice | null {
  if (!voices || voices.length === 0) return null;

  const scoreVoice = (v: SpeechSynthesisVoice): number => {
    const lang = v.lang.toLowerCase();
    const name = v.name.toLowerCase();
    if (!lang.startsWith("vi")) return -1;

    if (name.includes("hoaimy") && name.includes("online")) return 100;
    if (name.includes("namminh") && name.includes("online")) return 95;
    if (name.includes("google") && (lang.includes("vn") || name.includes("việt") || name.includes("vietnamese"))) return 90;
    if (name.includes("natural") || name.includes("online")) return 80;
    if (lang === "vi-vn" || lang === "vi_vn") return 70;
    return 50;
  };

  let best: SpeechSynthesisVoice | null = null;
  let bestScore = -1;
  for (const voice of voices) {
    const score = scoreVoice(voice);
    if (score > bestScore) {
      bestScore = score;
      best = voice;
    }
  }
  return best;
}

export function buildLiveWebSocketUrl(ticket: string): string {
  const rawBase = api.defaults.baseURL || "/api";
  let httpUrl: URL;
  if (/^https?:\/\//i.test(rawBase)) {
    httpUrl = new URL(rawBase);
  } else {
    httpUrl = new URL(rawBase, window.location.origin);
  }

  const wsProtocol = httpUrl.protocol === "https:" ? "wss:" : "ws:";
  const cleanPath = httpUrl.pathname.replace(/\/+$/, "");
  const encodedTicket = encodeURIComponent(ticket);
  return `${wsProtocol}//${httpUrl.host}${cleanPath}/ai/live?ticket=${encodedTicket}`;
}

export function float32ToPcm16Base64(
  samples: Float32Array,
  sourceRate: number,
  targetRate = 16000,
): { base64: string; rms: number } {
  let downsampled: Float32Array;
  if (Math.abs(sourceRate - targetRate) < 1) {
    downsampled = samples;
  } else {
    const ratio = sourceRate / targetRate;
    const outLength = Math.max(1, Math.floor(samples.length / ratio));
    downsampled = new Float32Array(outLength);
    for (let i = 0; i < outLength; i += 1) {
      const start = Math.floor(i * ratio);
      const end = Math.min(samples.length, Math.floor((i + 1) * ratio));
      if (end <= start) {
        downsampled[i] = samples[start] ?? 0;
      } else {
        let sum = 0;
        for (let j = start; j < end; j += 1) {
          sum += samples[j];
        }
        downsampled[i] = sum / (end - start);
      }
    }
  }

  const pcm16 = new Int16Array(downsampled.length);
  let sqSum = 0;
  for (let i = 0; i < downsampled.length; i += 1) {
    const clamped = Math.max(-1, Math.min(1, downsampled[i]));
    sqSum += clamped * clamped;
    pcm16[i] = clamped < 0 ? Math.round(clamped * 0x8000) : Math.round(clamped * 0x7fff);
  }

  const rms = Math.min(1, Math.sqrt(sqSum / Math.max(1, downsampled.length)) * 3.2);
  const bytes = new Uint8Array(pcm16.buffer);
  let binary = "";
  const chunkSize = 0x8000;
  for (let i = 0; i < bytes.length; i += chunkSize) {
    binary += String.fromCharCode(...bytes.subarray(i, i + chunkSize));
  }

  return { base64: btoa(binary), rms };
}

export function pcm16Base64ToFloat32(base64: string): { samples: Float32Array; rms: number } {
  const binary = atob(base64);
  const byteLen = binary.length;
  const bytes = new Uint8Array(byteLen);
  for (let i = 0; i < byteLen; i += 1) {
    bytes[i] = binary.charCodeAt(i);
  }

  const view = new DataView(bytes.buffer);
  const sampleCount = Math.floor(byteLen / 2);
  const samples = new Float32Array(sampleCount);
  let sqSum = 0;

  for (let i = 0; i < sampleCount; i += 1) {
    const int16 = view.getInt16(i * 2, true);
    const val = int16 / 32768;
    samples[i] = val;
    sqSum += val * val;
  }

  const rms = Math.min(1, Math.sqrt(sqSum / Math.max(1, sampleCount)) * 3.0);
  return { samples, rms };
}

export function createMicWorkletBlobUrl(): string {
  const code = `
class ShPcmCaptureProcessor extends AudioWorkletProcessor {
  constructor() {
    super();
    this._target = Math.max(1024, Math.floor(sampleRate * 0.1));
    this._buffer = new Float32Array(this._target);
    this._offset = 0;
  }

  process(inputs) {
    const input = inputs[0];
    if (!input || !input[0]) return true;
    const channel = input[0];
    let idx = 0;
    while (idx < channel.length) {
      const space = this._target - this._offset;
      const copyCount = Math.min(space, channel.length - idx);
      this._buffer.set(channel.subarray(idx, idx + copyCount), this._offset);
      this._offset += copyCount;
      idx += copyCount;
      if (this._offset >= this._target) {
        const chunk = this._buffer.slice(0);
        this.port.postMessage(chunk, [chunk.buffer]);
        this._offset = 0;
      }
    }
    return true;
  }
}
registerProcessor("sh-pcm-capture-processor", ShPcmCaptureProcessor);
`;
  const blob = new Blob([code], { type: "application/javascript" });
  return URL.createObjectURL(blob);
}
