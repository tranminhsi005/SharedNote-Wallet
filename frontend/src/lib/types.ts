export type ApiResponse<T> = { data: T; message: string };
export type Page<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
};
export type AuthResponse = {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
};
export type User = {
  id: string;
  username: string;
  email: string;
  fullName?: string | null;
  avatarUrl?: string | null;
  dateOfBirth?: string | null;
  age?: number | null;
  address?: string | null;
  createdAt: string;
};
export type Note = {
  id: string;
  ownerId: string;
  title: string;
  content?: string;
  color?: string | null;
  isPinned: boolean;
  permission?: number | null;
  isOwner?: boolean;
  canEdit?: boolean;
  canComment?: boolean;
  canManage?: boolean;
  createdAt: string;
  updatedAt: string;
  expiresAt?: string | null;
  isExpired?: boolean;
};
export type Todo = {
  id: string;
  noteId: string;
  title: string;
  description?: string | null;
  isCompleted: boolean;
  priority: number;
  dueDate?: string | null;
  position: number;
  isOverdue: boolean;
};
export type Wallet = {
  id: string;
  ownerId: string;
  role?: number;
  canManage?: boolean;
  name: string;
  type: string;
  currency: string;
  initialBalance: number;
  currentBalance: number;
  allowNegativeBalance: boolean;
  description?: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
};
export type Transaction = {
  id: string;
  walletId: string;
  createdByUserId?: string;
  createdByName?: string | null;
  type: number;
  amount: number;
  description?: string | null;
  transactionDate: string;
  createdAt: string;
  updatedAt: string;
};
export type Statistics = {
  currentBalance: number;
  totalIncome: number;
  totalExpense: number;
  transactionCount: number;
};
export type Notification = {
  id: string;
  type: number;
  title?: string;
  message?: string;
  noteId?: string;
  commentId?: string;
  isRead: boolean;
  createdAt: string;
};
export type Comment = {
  id: string;
  noteId: string;
  userId: string;
  username: string;
  fullName?: string | null;
  content: string;
  canEdit?: boolean;
  canDelete?: boolean;
  createdAt: string;
  updatedAt: string;
};
export type SharedUser = {
  userId: string;
  username: string;
  fullName?: string | null;
  permission: number;
  createdAt: string;
  updatedAt: string;
};
export type WalletMember = {
  userId: string;
  username: string;
  fullName?: string | null;
  role: number;
  joinedAt: string;
  isActive: boolean;
};
export type Transfer = {
  id: string;
  fromWalletId: string;
  toWalletId: string;
  fromWalletName?: string | null;
  toWalletName?: string | null;
  createdByUserId: string;
  createdByName?: string | null;
  amount: number;
  description?: string | null;
  transferDate: string;
  createdAt: string;
};
export type AuditLog = {
  id: string;
  walletId: string;
  userId?: string | null;
  userName?: string | null;
  action: string;
  entityType: string;
  entityId?: string | null;
  oldValue?: string | null;
  newValue?: string | null;
  createdAt: string;
};
