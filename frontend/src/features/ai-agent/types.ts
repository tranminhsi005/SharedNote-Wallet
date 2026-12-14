export type VoiceDraftIntent =
  | "create_note"
  | "create_wallet"
  | "share_note"
  | "share_wallet"
  | "unknown";

export type VoiceDraftTargetItem = {
  id: string;
  name: string;
  canManage: boolean;
};

export type VoiceDraftMissingField = {
  field: string;
  label: string;
  required: boolean;
  suggestion: string;
};

export type VoiceDraftPayload = {
  noteTitle?: string | null;
  noteContent?: string | null;
  noteColor?: string | null;
  noteExpiresAt?: string | null;
  hasRecurringReminder?: boolean | null;
  recurrenceUnit?: string | null;
  recurrenceInterval?: number | null;
  recurrenceAt?: string | null;

  walletName?: string | null;
  walletType?: string | null;
  walletCurrency?: string | null;
  walletInitialBalance?: number | null;
  walletAllowNegativeBalance?: boolean | null;
  walletMonthlyBudget?: number | null;
  walletDescription?: string | null;

  targetType?: "note" | "wallet" | null;
  targetId?: string | null;
  targetName?: string | null;
  shareUsernameOrEmail?: string | null;
  notePermission?: number | null;
  walletRole?: number | null;
};

export type VoiceDraftResponse = {
  intent: VoiceDraftIntent;
  transcript: string;
  source: "gemini" | "fallback";
  summary: string;
  draft: VoiceDraftPayload;
  missingFields: VoiceDraftMissingField[];
  warnings: string[];
};

export type VoiceEvidenceRecord = {
  id: string;
  createdAt: string;
  transcript: string;
  intent: VoiceDraftIntent;
  summary: string;
  source: "gemini" | "fallback";
  targetName?: string | null;
  missingFields: VoiceDraftMissingField[];
};

export type AiDraftHandoffState = {
  intent: Exclude<VoiceDraftIntent, "unknown">;
  transcript: string;
  createdAt: string;
  source: "gemini" | "fallback";
  draft: VoiceDraftPayload;
  missingFields: VoiceDraftMissingField[];
};
