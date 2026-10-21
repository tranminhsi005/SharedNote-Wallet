# SharedNote Frontend Memory

> Generated from the current repository on 2026-10-21. This file is the working context for understanding, maintaining, and extending the frontend application. Treat source code as authoritative if this document differs from implementation.

---

## 1. Project overview

**SharedNote Frontend** is a modern Single Page Application (SPA) built with **React 18**, **TypeScript**, and **Vite**, designed for managing collaborative notes, task lists (todos), and personal/shared wallets.

### Technology Stack & Core Libraries:
- **Framework & Runtime**: React 18 (`react`, `react-dom`), TypeScript (`~5.6.2`), Vite (`^6.0.5`).
- **Data Fetching & Server State**: `@tanstack/react-query` (v5.59) for declarative asynchronous caching, refetching, and mutations.
- **Routing**: `react-router-dom` (v7.1) with nested layouts, guards, and motion transitions.
- **Animations & Micro-interactions**: `framer-motion` (v11.15) for page entry/exit motions and sliding pill indicators (`layoutId`).
- **Icons**: `lucide-react` combined with pixel-perfect custom PNG asset icons via `<AssetIcon />`.
- **HTTP Client**: `axios` (v1.7) configured with JWT Bearer injection and automatic silent token refresh via response interceptors.
- **Styling**: Vanilla CSS in `src/styles/globals.css` using custom design tokens, modern dark palette, glassmorphism, responsive grid layouts, and skeleton loaders.

---

## 2. Directory structure

```text
frontend/
├── public/
│   ├── assets/
│   │   └── icons/                       # Pixel-perfect custom asset icons
│   │       ├── add.png                  # Add / Create action
│   │       ├── delete.png               # Delete / Trash action
│   │       ├── edit.png                 # Edit action
│   │       ├── share.png                # Share note / wallet
│   │       ├── linkto.png               # External / navigation link
│   │       ├── tick.png                 # Success / Checkmark
│   │       └── Note.gif                 # Animated logo / illustration
│   └── vite.svg
├── src/
│   ├── app/
│   │   └── App.tsx                      # Root component: Shell layout, Sidebar, AuthGuard, Routes
│   ├── components/
│   │   └── ui.tsx                       # Reusable UI primitives: Button, Card, PageHeader, Loading, Empty, ErrorBox, AssetIcon
│   ├── features/
│   │   ├── auth/
│   │   │   └── pages.tsx                # LoginPage & RegisterPage
│   │   ├── dashboard/
│   │   │   ├── DashboardAllWalletsPage.tsx # Dynamic dashboard (wallet selector, finance stats, recent notes & tx)
│   │   │   └── DashboardPage.tsx        # Alternate single-wallet dashboard view
│   │   ├── notes/
│   │   │   └── pages.tsx                # NotesPage, NoteDetailPage, TrashPage, ShareModal
│   │   ├── notifications/
│   │   │   └── NotificationsPage.tsx    # User notifications list & mark as read
│   │   ├── profile/
│   │   │   └── ProfilePage.tsx          # User profile view/edit & password update
│   │   ├── todos/
│   │   │   └── TodosPage.tsx            # Standalone task/todo manager linked to notes
│   │   └── wallets/
│   │       ├── pages.tsx                # WalletsPage (list/create) & WalletDetailPage (balance, income/expense tx, transfer)
│   │       └── WalletSettingsPage.tsx   # Wallet management: members (Owner, Editor, Viewer), transfer history, audit logs
│   ├── lib/
│   │   ├── apiClient.ts                 # Axios instance with interceptors for Bearer auth & refresh token
│   │   ├── authStorage.ts               # LocalStorage wrapper for access & refresh tokens
│   │   ├── format.ts                    # Utility formatters: money (currency-aware), date, initials
│   │   └── types.ts                     # TypeScript definitions matching Backend API contracts
│   ├── styles/
│   │   └── globals.css                  # Global styles, variables, typography, component CSS
│   ├── main.tsx                         # Application bootstrap & QueryClientProvider setup
│   └── vite-env.d.ts                    # Vite client types declaration
├── index.html                           # HTML entry point
├── package.json                         # Dependencies & npm scripts
├── tsconfig.json                        # TypeScript root configuration
├── tsconfig.app.json                    # TypeScript app configuration
└── vite.config.ts                       # Vite configuration
```

---

## 3. Application routing & layout architecture

Routing is defined in `src/app/App.tsx` using `react-router-dom`:

| Path | Component | Guard | Description |
| :--- | :--- | :--- | :--- |
| `/login` | `LoginPage` | Public | User authentication via username/email & password |
| `/register` | `RegisterPage` | Public | Account registration |
| `/dashboard` | `DashboardAllWalletsPage` | `AuthGuard` | Overview dashboard with wallet selector, financial summary, and recent activity |
| `/notes` | `NotesPage` | `AuthGuard` | Main collaborative notes list with search and tags |
| `/notes/:noteId` | `NoteDetailPage` | `AuthGuard` | Note editor, inline todos, comments, and sharing settings |
| `/notes/trash` | `TrashPage` | `AuthGuard` | Deleted notes bin with restore and permanent delete options |
| `/wallets` | `WalletsPage` | `AuthGuard` | Grid list of user's personal and shared wallets |
| `/wallets/:walletId` | `WalletDetailPage` | `AuthGuard` | Real-time wallet balance, income/expense transaction form, transfer funds |
| `/wallets/:walletId/settings` | `WalletSettingsPage` | `AuthGuard` | Manage members (roles: Owner/Editor/Viewer), transfer history, audit log |
| `/notifications` | `NotificationsPage` | `AuthGuard` | Notification list with mark-read actions and unread count |
| `/profile` | `ProfilePage` | `AuthGuard` | Profile details (Full name, DoB, Address, Avatar) and change password |
| `*` | `Navigate to="/"` | Any | Fallback redirect |

### Shell Structure:
- **`AuthGuard`**: Checks `authStorage.get()`. If token is missing, redirects to `/login`.
- **`Sidebar`**: Collapsible sidebar with brand identity, animated active indicators (`nav-active-pill`), route items, avatar link to `/profile`, and trash bin.
- **`PageMotion`**: Wraps routed content inside `framer-motion` `<AnimatePresence mode="wait">` for smooth page entrance/exit transitions.
- **`logout-float-btn`**: Fixed floating button for instantaneous logout.

---

## 4. Authentication & HTTP client (`apiClient.ts`)

- **Base URL**: Reads `import.meta.env.VITE_API_BASE_URL` or defaults to `https://localhost:7264/api`.
- **Token Storage**: Managed in `localStorage` under key `sharednote_auth` via `authStorage.ts` (`{ accessToken, refreshToken, expiresAt }`).
- **Request Interceptor**:
  - Automatically attaches `Authorization: Bearer <accessToken>` to every outgoing request.
- **Response Interceptor & Token Refresh**:
  - Catches HTTP `401 Unauthorized`.
  - Queues pending requests through a shared `refreshPromise` to prevent duplicate refresh calls.
  - Calls `POST /auth/refresh` with `{ refreshToken }`.
  - On successful refresh: updates `authStorage`, reapplies the new token, and retries the original request.
  - On failure: purges `authStorage` and redirects to `/login`.

---

## 5. Domain features & State management

### 5.1. Dashboard (`features/dashboard`)
- **`DashboardAllWalletsPage`**:
  - Fetches all available wallets (`['wallets']`) and their statistics in parallel using `useQueries`.
  - Automatically defaults to the wallet with the highest transaction volume.
  - Provides a wallet selector allowing instant switching of current balance, income, expense, and transaction list.
  - Displays recent notes (`['notes', 'dashboard']`).

### 5.2. Notes & Collaboration (`features/notes`)
- **`NotesPage`**:
  - Queries notes with pagination, tag filtering, and search keywords.
  - Pinning/unpinning, archiving/unarchiving notes.
- **`NoteDetailPage`**:
  - Supports title, content editing, background color tagging.
  - Embedded **Todos**: Priority badges (`Low`, `Medium`, `High`, `Urgent`), toggle completion with immediate cache invalidation (`['todos', noteId]`).
  - Embedded **Comments**: Real-time listing, create, edit, and delete comments (`['comments', noteId]`).
  - **`ShareModal`**: Share note with other users by username/email with permissions:
    - `1`: `Viewer`
    - `2`: `Commenter`
    - `3`: `Editor`

### 5.3. Wallets & Personal Finance (`features/wallets`)
- **`WalletsPage`**:
  - Displays wallet cards with currency formatting (`money(amount, currency)`).
  - Modal form to create new wallets (Currency, Type, Initial Balance, Allow Negative Balance).
- **`WalletDetailPage`**:
  - Real-time display of current balance and statistical breakdown (Total Income, Total Expense, Net Change, Transaction Count).
  - **Add Transaction**: Tab toggle between **Thu nhập (Income - Type 1)** and **Chi phí (Expense - Type 2)** with animated toggle pill.
  - **Transfer Funds**: Inter-wallet transfers between wallets sharing the same currency.
- **`WalletSettingsPage`**:
  - **Thành viên (Members)**: Manage shared wallet access with role indicators:
    - `1`: `Owner`
    - `2`: `Editor`
    - `3`: `Viewer`
  - **Lịch sử chuyển tiền (Transfers)**: Auditable transfer history table.
  - **Nhật ký hoạt động (Audit Logs)**: Detailed change logs with timestamps and actors.

> [!IMPORTANT]
> **Wallet Cache Invalidation Pattern**:
> When creating a transaction (income/expense) or executing a transfer, always invalidate both the global list and individual wallet queries:
> ```ts
> await Promise.all([
>   qc.invalidateQueries({ queryKey: ["wallets"] }),
>   qc.invalidateQueries({ queryKey: ["wallets", walletId] }),
>   qc.invalidateQueries({ queryKey: ["stats", walletId] }),
>   qc.invalidateQueries({ queryKey: ["statistics", walletId] }),
>   qc.invalidateQueries({ queryKey: ["tx", walletId] }),
>   qc.invalidateQueries({ queryKey: ["transactions", walletId] }),
> ]);
> await Promise.all([wallet.refetch(), stats.refetch(), tx.refetch()]);
> ```

### 5.4. Profile & Account (`features/profile`)
- **`ProfilePage`**:
  - Fetches current user via `GET /users/me` (`queryKey: ['me']`).
  - Edit form with `isDirty` detection: the "Lưu thay đổi" (Save) button is only enabled when actual changes are made.
  - Clean state preservation: saving does not wipe form fields.
  - Password change section (`PUT /users/me/password`).

### 5.5. Notifications (`features/notifications`)
- **`NotificationsPage`**:
  - Lists notifications with read/unread visual distinction.
  - Actions to mark individual or all notifications as read (`PATCH /notifications/{id}/read`).
  - Invalidation triggers menu badge count updates.

---

## 6. Shared UI components & Design system

Reusable components located in `src/components/ui.tsx`:
- `<AssetIcon name="add.png" size={16} />`: Standardized wrapper for image assets in `/assets/icons/`.
- `<Button variant="primary" | "secondary" | "ghost" | "danger" />`: Common button primitive.
- `<Card />`: Elevated surface container with subtle borders and hover states.
- `<PageHeader eyebrow="..." title="..." action={...} />`: Unified page header with breadcrumb eyebrow and title.
- `<Loading />`: Skeleton placeholder screen with pulse animation and loader icon.
- `<ErrorBox onRetry={...} />`: Error container with built-in retry trigger.
- `<Empty title="...">`: Empty state illustration and fallback text.

### Typography & Styling Standards (`globals.css`):
- Uses CSS custom properties (`--bg`, `--card-bg`, `--accent`, `--danger`, `--border`, `--text`, `--muted`).
- Modern dark theme as primary interface.
- Responsive breakpoints for mobile (`@media (max-width: 768px)` and `@media (max-width: 1024px)`).
- Accessibility: Focus-visible rings and readable contrast.

---

## 7. Build, Scripts & Verification

- **Start Dev Server**: `npm run dev` (runs Vite dev server on `http://localhost:5173`).
- **Production Build**: `npm run build` (`tsc -b && vite build` - validates full TypeScript typing and outputs bundle to `dist/`).
- **Preview Bundle**: `npm run preview`.
