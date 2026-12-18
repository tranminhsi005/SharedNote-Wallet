export type ReportPeriod = "week" | "month" | "year" | "custom";
export type ReportDomain = "transactions" | "wallets" | "todos" | "notes";
export type ReportTone = "accent" | "white" | "lime-soft" | "muted" | "danger";

export type ReportBarBucket = {
  key: string;
  label: string;
  primary: number;
  secondary: number;
  tertiary: number;
};

export type ReportPieSlice = {
  key: string;
  label: string;
  value: number;
  tone: ReportTone;
};

export type NoteReportItem = {
  id: string;
  title: string;
  isPinned: boolean;
  isShared: boolean;
  isExpired: boolean;
  createdAt: string;
  updatedAt: string;
  expiresAt?: string | null;
  todoCount: number;
};

export type NotesReportSection = {
  totalInPeriod: number;
  pinnedCount: number;
  sharedWithMeCount: number;
  expiredCount: number;
  activeCount: number;
  barSeries: ReportBarBucket[];
  pieSlices: ReportPieSlice[];
  items: NoteReportItem[];
};

export type TodoReportItem = {
  id: string;
  noteId: string;
  noteTitle: string;
  title: string;
  isCompleted: boolean;
  isOverdue: boolean;
  priority: number;
  dueDate?: string | null;
  createdAt: string;
  completedAt?: string | null;
};

export type TodosReportSection = {
  totalInPeriod: number;
  completedCount: number;
  pendingCount: number;
  overdueCount: number;
  urgentCount: number;
  completionRate: number;
  barSeries: ReportBarBucket[];
  pieSlices: ReportPieSlice[];
  prioritySlices: ReportPieSlice[];
  items: TodoReportItem[];
};

export type WalletCurrencySummary = {
  currency: string;
  walletCount: number;
  totalBalance: number;
  totalIncome: number;
  totalExpense: number;
};

export type WalletReportItem = {
  id: string;
  name: string;
  type: string;
  currency: string;
  initialBalance: number;
  currentBalance: number;
  monthlyBudget?: number | null;
  incomeInPeriod: number;
  expenseInPeriod: number;
  netInPeriod: number;
  transactionCount: number;
  isOverBudget: boolean;
  isNegative: boolean;
};

export type WalletsReportSection = {
  totalWallets: number;
  primaryCurrency: string;
  totalBalancePrimaryCurrency: number;
  overBudgetOrNegativeCount: number;
  totalExpenseInPeriod: number;
  totalIncomeInPeriod: number;
  currencyTotals: WalletCurrencySummary[];
  barSeries: ReportBarBucket[];
  pieSlices: ReportPieSlice[];
  items: WalletReportItem[];
};

export type TransactionReportItem = {
  id: string;
  walletId: string;
  walletName: string;
  currency: string;
  type: number;
  amount: number;
  description: string;
  transactionDate: string;
};

export type TransactionsReportSection = {
  totalCount: number;
  currency: string;
  totalIncome: number;
  totalExpense: number;
  netChange: number;
  averageExpense: number;
  barSeries: ReportBarBucket[];
  pieSlices: ReportPieSlice[];
  items: TransactionReportItem[];
};

export type OverviewReportResponse = {
  period: ReportPeriod;
  fromDateUtc: string;
  toDateUtc: string;
  bucketUnit: "day" | "week" | "month";
  notes: NotesReportSection;
  todos: TodosReportSection;
  wallets: WalletsReportSection;
  transactions: TransactionsReportSection;
};
