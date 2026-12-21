export type VoiceDraftIntent =
  | "create_note"
  | "update_note"
  | "share_note"
  | "add_comment"
  | "create_todo"
  | "update_todo"
  | "create_wallet"
  | "update_wallet"
  | "share_wallet"
  | "create_transaction"
  | "update_transaction"
  | "create_transfer"
  | "update_profile"
  | "navigate"
  | "open_note"
  | "open_wallet"
  | "open_todo"
  | "find_transaction"
  | "restore_note"
  | "pin_note"
  | "view_wallet_report"
  | "update_comment"
  | "toggle_todo"
  | "filter_todos"
  | "chat_answer"
  | "unsupported"
  | "unknown";

export type VoiceDraftTargetItem = {
  id: string;
  name: string;
  canManage: boolean;
};

export type VoiceDraftTodoItem = {
  id: string;
  noteId: string;
  title: string;
};

export type VoiceDraftTransactionItem = {
  id: string;
  walletId: string;
  description: string;
  amount: number;
  type: number;
  transactionDate?: string | null;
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

  todoId?: string | null;
  todoTitle?: string | null;
  todoPriority?: number | null;
  todoDueDate?: string | null;

  commentContent?: string | null;

  walletName?: string | null;
  walletType?: string | null;
  walletCurrency?: string | null;
  walletInitialBalance?: number | null;
  walletAllowNegativeBalance?: boolean | null;
  walletMonthlyBudget?: number | null;
  walletDescription?: string | null;

  transactionId?: string | null;
  transactionType?: number | null;
  transactionAmount?: number | null;
  transactionDescription?: string | null;

  fromWalletId?: string | null;
  fromWalletName?: string | null;
  toWalletId?: string | null;
  toWalletName?: string | null;
  transferAmount?: number | null;
  transferDescription?: string | null;

  profileFullName?: string | null;
  profileAddress?: string | null;
  profileDateOfBirth?: string | null;

  targetType?: "note" | "wallet" | null;
  targetId?: string | null;
  targetName?: string | null;
  shareUsernameOrEmail?: string | null;
  notePermission?: number | null;
  walletRole?: number | null;
  navigatePath?: string | null;
  searchQuery?: string | null;
  findLatest?: boolean | null;
  notePinAction?: boolean | null;
  walletSettingsTab?: "members" | "transfers" | "audit" | null;
  reportFromDate?: string | null;
  reportToDate?: string | null;
  reportDomain?: "transactions" | "wallets" | "todos" | "notes" | null;
  reportPeriod?: "week" | "month" | "year" | "custom" | null;
  todoItems?: VoiceDraftTodoDraftItem[] | null;

  commentId?: string | null;
  notificationId?: string | null;
  todoCompleteAction?: boolean | null;
  todoIds?: string[] | null;
  todoTitles?: string[] | null;

  todoFilterStatus?: "open" | "done" | "overdue" | "all" | null;
  todoFilterPriority?: number | null;
  todoSortBy?: "dueDate" | "createdAt" | null;
  todoSortDirection?: "asc" | "desc" | null;
};

export type VoiceDraftTodoDraftItem = {
  title: string;
  priority?: number | null;
  dueDate?: string | null;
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
  intent: Exclude<VoiceDraftIntent, "unknown" | "unsupported" | "chat_answer">;
  transcript: string;
  createdAt: string;
  source: "gemini" | "fallback";
  draft: VoiceDraftPayload;
  missingFields: VoiceDraftMissingField[];
};

export type ShAgentHistoryMessage = {
  role: "user" | "model";
  text: string;
};

export type ShAgentPageContext = {
  currentPath: string;
  currentSearch?: string;
  pageTitle: string;
  activeEntityType?: "note" | "wallet" | null;
  activeEntityId?: string | null;
  activeTab?: string | null;
};

export type ShAgentChatRequest = {
  message: string;
  inputMode?: "text" | "voice";
  clientNowIso?: string;
  pageContext?: ShAgentPageContext;
  history?: ShAgentHistoryMessage[];
};

export type ShAgentUiAction = {
  type: "none" | "navigate" | "draft" | "highlight";
  intent: VoiceDraftIntent;
  navigatePath?: string | null;
  draft?: VoiceDraftPayload | null;
  missingFields: VoiceDraftMissingField[];
  targetLabel?: string | null;
};

export type ShAgentChoiceOption = {
  id: string;
  label: string;
  replyText: string;
};

export type ShAgentChatResponse = {
  reply: string;
  source: "gemini" | "fallback" | "guard";
  action: ShAgentUiAction;
  choices?: ShAgentChoiceOption[];
  grounded: boolean;
  toolsUsed: string[];
  warnings: string[];
  refused: boolean;
};

export type ShChatMessage = {
  id: string;
  role: "user" | "ai";
  text: string;
  createdAt: string;
  inputMode?: "text" | "voice";
  source?: "gemini" | "fallback" | "guard";
  grounded?: boolean;
  refused?: boolean;
  toolsUsed?: string[];
  action?: ShAgentUiAction | null;
  choices?: ShAgentChoiceOption[];
  handoff?: AiDraftHandoffState | null;
};

export type ShLiveVoiceOption = "Aoede" | "Kore" | "Puck" | "Zephyr";

export type ShLiveCallMode = "gemini-live" | "handsfree-fallback";

export type ShLiveCallPhase =
  | "idle"
  | "connecting"
  | "listening"
  | "thinking"
  | "speaking"
  | "error";

export type ShLiveTicketResponse = {
  liveAvailable: boolean;
  ticket?: string | null;
  model?: string | null;
  voiceName?: string | null;
  fallbackReason?: string | null;
  expiresAt?: string | null;
};
