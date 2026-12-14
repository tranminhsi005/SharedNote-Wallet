import type { VoiceEvidenceRecord } from "./types";

const KEY_PREFIX = "sharednote_voice_evidence_v1";
const MAX_ITEMS = 30;

function storageKey(userKey?: string): string {
  return userKey ? `${KEY_PREFIX}:${userKey}` : KEY_PREFIX;
}

export function getVoiceEvidence(userKey?: string): VoiceEvidenceRecord[] {
  try {
    const raw = localStorage.getItem(storageKey(userKey));
    if (!raw) return [];
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}

export function saveVoiceEvidence(
  record: VoiceEvidenceRecord,
  userKey?: string,
): VoiceEvidenceRecord[] {
  const next = [record, ...getVoiceEvidence(userKey)].slice(0, MAX_ITEMS);
  try {
    localStorage.setItem(storageKey(userKey), JSON.stringify(next));
  } catch {
    // Ignore quota errors silently so draft handoff never fails
  }
  return next;
}

export function clearVoiceEvidence(userKey?: string): void {
  try {
    localStorage.removeItem(storageKey(userKey));
  } catch {
    // Ignore storage removal errors
  }
}
