# SharedNote Backend Memory

> Generated from the current repository on 2026-09-29. This file is the working context for building a frontend against the backend. Treat source code and Swagger as authoritative if this document differs from implementation.

## 1. Project overview

SharedNote is a .NET 9 Web API for personal/collaborative notes, todos, comments, sharing, notifications, and shared wallets/personal finance.

Solution projects:

- `src/SharedNote.API`: ASP.NET Core controllers, middleware, startup.
- `src/SharedNote.Application`: DTOs, validators, services, authorization, repository/service interfaces.
- `src/SharedNote.Domain`: entities, enums, domain behavior and exceptions.
- `src/SharedNote.Infrastructure`: EF Core/PostgreSQL, repositories, configurations, JWT/password/refresh-token implementations.
- `tests`: unit/integration test projects; currently only starter test files are present.

### Detailed Directory Structure

```text
SharedNote/
├── .vscode/                                 # VS Code & MCP configurations
│   ├── mcp.json                             # codebase-memory-mcp configuration
│   └── CODEBASE_MEMORY.md                   # Full project memory document
├── .codebase-memory/                        # MCP persistent graph database (.zst)
├── frontend/                                # React + TypeScript + Vite SPA
├── tests/
│   ├── SharedNote.UnitTests/                # Unit test suite
│   └── SharedNote.IntegrationTests/         # Integration test suite
└── src/
    ├── SharedNote.Domain/                   # Core business domain (No external dependencies)
    │   ├── Entities/                        # User, RefreshToken, Note, Todo, Comment, Tag,
    │   │                                    # NoteShare, Notification, Wallet, WalletMember,
    │   │                                    # WalletTransaction, WalletTransfer, WalletAuditLog
    │   ├── Enums/                           # NotePermission, WalletMemberRole, TodoPriority,
    │   │                                    # WalletTransactionType, NotificationType
    │   ├── Exceptions/                      # Domain-specific exceptions
    │   ├── Constants/                       # Domain constants
    │   └── ValueObjects/                    # Domain value objects
    │
    ├── SharedNote.Application/              # Application business logic & use cases
    │   ├── Authorization/                   # Access services (WalletAccessService, NoteAccessService)
    │   ├── Common/                          # Exceptions, Helpers, Models, Paging
    │   ├── Constants/                       # Application policy constants
    │   ├── DTOs/                            # Data transfer objects
    │   │   ├── Auth/                        # Login, Register, RefreshToken, AuthResponse
    │   │   ├── Users/                       # UserProfile, UpdateProfile, ChangePassword
    │   │   ├── Notes/                       # Create/Update Note, TrashNote, NoteResponse
    │   │   ├── Todos/                       # Create/Update Todo, TodoResponse
    │   │   ├── Comments/                    # Create/Update Comment, CommentResponse
    │   │   ├── Sharing/                     # ShareNote, UpdatePermission, SharedUser
    │   │   ├── Notifications/               # NotificationResponse
    │   │   ├── Wallets/                     # Wallet, Members, Transactions, Transfers, Statistics
    │   │   └── WalletAuditLogs/             # WalletAuditLogResponse
    │   ├── Interfaces/                      # IUnitOfWork, repository & service interfaces
    │   ├── Services/                        # NoteService, WalletService, WalletTransactionService,...
    │   ├── Validators/                      # FluentValidation request validators
    │   └── Extensions/                      # Application dependency injection (AddApplication)
    │
    ├── SharedNote.Infrastructure/           # Data persistence & external services
    │   ├── Data/                            # AppDbContext, Migrations/
    │   ├── Configurations/                  # EF Core EntityTypeConfiguration (Fluent API)
    │   ├── Repositories/                    # EF Core repository implementations
    │   ├── Authentication/                  # JwtService, TokenGenerator
    │   ├── Security/                        # PasswordHasher
    │   ├── Services/                        # CurrentUserService, AuditLogService
    │   ├── Seed/                            # Database seeders
    │   └── Extensions/                      # Infrastructure dependency injection (AddInfrastructure)
    │
    └── SharedNote.API/                      # Web API presentation layer
        ├── Controllers/                     # AuthController, NotesController, WalletsController,...
        ├── Middleware/                      # ExceptionHandlingMiddleware, LoggingMiddleware
        ├── Extensions/                      # ServiceCollection & WebApplication extensions
        ├── Swagger/                         # Swagger / OpenAPI schema configurations
        ├── appsettings.json                 # Base configuration & connection strings
        └── Program.cs                       # Application entry point & HTTP pipeline setup
```

Stack and conventions:

- .NET 9, C# nullable enabled, implicit usings enabled.
- PostgreSQL through EF Core 9 + Npgsql.
- Controllers use attribute routing and async methods.
- Authenticated routes use `[Authorize]`; auth routes are anonymous by omission.
- IDs are GUIDs. Dates are stored/created as UTC; clients should send ISO-8601 dates and display in local time.
- Responses commonly use `ApiResponse<T> { data, message }`, while list endpoints use `PagedResult<T>`-like objects or direct arrays depending on controller/service.
- Validation failures are HTTP 422. Domain/application errors are returned as RFC 7807 `ProblemDetails`.

## 2. Local development and configuration

`.vscode/mcp.json` configures the `codebase-memory-mcp` executable for codebase memory tooling.

The API reads:

- `ConnectionStrings:DefaultConnection` for PostgreSQL.
- `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SecretKey`, `Jwt:AccessTokenExpirationMinutes`, `Jwt:RefreshTokenExpirationDays`.

Current defaults in `appsettings.json`: issuer `SharedNote.Api`, audience `SharedNote.Client`, access token 15 minutes, refresh token 7 days. The JWT secret is expected from user secrets/environment in a safe deployment; do not expose or commit secrets.

Development Swagger is at `/swagger`, and the API is HTTPS redirected. The backend configures Swagger Bearer auth using `Authorization: Bearer <accessToken>`.

## 3. Authentication contract

`POST /api/auth/register` — body `RegisterRequest`; returns `ApiResponse<AuthResponse>`.

`POST /api/auth/login` — body `LoginRequest`; returns `ApiResponse<AuthResponse>`.

`POST /api/auth/refresh` — body `RefreshTokenRequest`; returns a new `AuthResponse`.

`POST /api/auth/logout` — revokes the supplied refresh token/session.

JWT validation requires issuer, audience, signature, expiration and zero clock skew. Access token lifetime is short; frontend should keep the refresh token securely, attach the access token to API calls, refresh on expiry, and redirect to login after refresh failure.

Auth response fields should be read from `DTOs/Auth/AuthResponse.cs` rather than hard-coded assumptions; it contains the access/refresh token contract and user identity data.

## 4. User profile API

- `GET /api/users/me` — current user profile.
- `PUT /api/users/me` — body `UpdateProfileRequest`; updates profile fields.
- `PUT /api/users/me/password` — body `ChangePasswordRequest`; changes password.

User fields include id, username, email, optional full name/avatar/date of birth/address, created/updated timestamps and active state.

## 5. Notes API

Base route: `/api/notes` (authenticated).

- `POST /api/notes` — create note, body `CreateNoteRequest`.
- `GET /api/notes` — query `NoteQuery`; list/search/filter notes.
- `GET /api/notes/{id}` — note detail.
- `PUT /api/notes/{id}` — body `UpdateNoteRequest`.
- `DELETE /api/notes/{id}` — soft-delete/archive behavior according to service.
- `POST /api/notes/{id}/archive` — archive.
- `POST /api/notes/{id}/unarchive` — unarchive.
- `POST /api/notes/{id}/pin` — pin.
- `POST /api/notes/{id}/unpin` — unpin.
- `POST /api/notes/{id}/restore` — restore from trash.
- `DELETE /api/notes/{id}/permanent` — permanent delete.
- `GET /api/notes/trash` — trash list, represented by `TrashNoteResponse`.

Notes support title/content, ownership, archive/pin/trash state, timestamps, todos, comments and sharing. Access is enforced by `NoteAccessService`; permissions are `Viewer`, `Commenter`, `Editor`. Do not assume that a note returned to the UI is editable: use the permission returned by the sharing/detail contract and handle 403.

## 6. Note sharing API

Base route: `/api/notes/{noteId}/shares` (authenticated).

- `POST /api/notes/{noteId}/shares` — body `ShareNoteRequest`, share with a user.
- `GET /api/notes/{noteId}/shares` — list shared users (`SharedUserResponse`).
- `PUT /api/notes/{noteId}/shares/{userId}` — body permission change request.
- `DELETE /api/notes/{noteId}/shares/{userId}` — revoke access.

Sharing produces notifications and audit events. Permissions are numeric enum values: Viewer=1, Commenter=2, Editor=3.

## 7. Todo API

Routes are authenticated and intentionally mixed under `/api`:

- `POST /api/notes/{noteId}/todos` — body `CreateTodoRequest`.
- `GET /api/notes/{noteId}/todos` — query `TodoQuery`.
- `GET /api/todos/{id}` — detail.
- `PUT /api/todos/{id}` — body `UpdateTodoRequest`.
- `DELETE /api/todos/{id}` — delete.
- `PATCH /api/todos/{id}/complete` — complete.
- `PATCH /api/todos/{id}/uncomplete` — uncomplete.

Todo priority enum: Low=1, Medium=2, High=3, Urgent=4. Todo data includes title, optional description, completion state/completedAt, priority, optional due date and position. A todo is overdue when incomplete and due date is before UTC now.

## 8. Comments and notifications

Comments (authenticated):

- `POST /api/notes/{noteId}/comments` — body `CreateCommentRequest`.
- `GET /api/notes/{noteId}/comments` — list comments.
- `PUT /api/comments/{id}` — body `UpdateCommentRequest`.
- `DELETE /api/comments/{id}` — delete.

Notifications:

- `GET /api/notifications` — current user notifications.
- `PATCH /api/notifications/{id}/read` — mark read.

Notification types: NoteShared=1, PermissionChanged=2, ShareRevoked=3, CommentAdded=4. UI should support unread/read state and optimistic read marking with rollback on failure.

## 9. Wallet/finance API

All wallet routes are authenticated. Wallet member access is enforced by `WalletAccessService`; roles are Owner=1, Editor=2, Viewer=3.

Wallets (`/api/wallets`):

- `POST /api/wallets` — create, body `CreateWalletRequest`.
- `GET /api/wallets` — list wallets available to current user.
- `GET /api/wallets/{id}` — detail.
- `PUT /api/wallets/{id}` — body `UpdateWalletRequest`.
- `DELETE /api/wallets/{id}` — deactivate/delete according to service.

Wallet fields include name, type, currency, initial/current balance, description, active state and a GUID `Version` concurrency token. A wallet may disallow negative balance. Transactions/transfers mutate the balance and use transactional unit-of-work behavior.

Members (`/api/wallets/{walletId}/members`):

- `GET` list members.
- `POST` add member, body `AddWalletMemberRequest`.
- `PUT /{userId}` update role, body `UpdateWalletMemberRoleRequest`.
- `DELETE /{userId}` remove/deactivate member.

Categories (`/api/wallets/{walletId}/categories`):

- `GET` list.
- `POST` create, body `CreateWalletCategoryRequest`.
- `PUT /{id}` update, body `UpdateWalletCategoryRequest`.
- `DELETE /{id}` deactivate/delete.

Category type enum: Income=1, Expense=2.

Transactions (`/api/wallets/{walletId}/transactions`):

- `GET` list with `GetWalletTransactionsRequest`: page, pageSize, type, categoryId, fromDate, toDate, minAmount, maxAmount, keyword, sortBy (default `transactionDate`), sortDirection (default `desc`).
- `GET /{id}` detail.
- `POST` create, body `CreateWalletTransactionRequest`.
- `PUT /{id}` update, body `UpdateWalletTransactionRequest`.
- `DELETE /{id}` delete/reverse.

Transaction type enum: Income=1, Expense=2. Amounts are decimal and should be formatted using the wallet currency; do not use floating-point arithmetic in frontend calculations.

Transfers:

- `POST /api/wallet-transfers` — body `CreateWalletTransferRequest` with fromWalletId, toWalletId, amount, description, transferDate.
- `GET /api/wallets/{walletId}/transfers` — transfers involving the wallet.
- `GET /api/wallet-transfers/{id}` — detail.

Statistics:

- `GET /api/wallets/{walletId}/statistics` — optional `fromDate`, `toDate`; returns current balance, total income, total expense, net change, transaction count and category breakdown.
- `GET /api/wallets/{walletId}/dashboard` — returns wallet identity/currency plus statistics.

Wallet audit logs: `GET /api/wallets/{walletId}/audit-logs` with page/pageSize, action, entityType, fromDate and toDate. Response is paged and includes old/new JSON/string values where available.

## 10. Persistence model

EF Core `AppDbContext` exposes: `Users`, `RefreshTokens`, `Notes`, `Todos`, `NoteShares`, `Comments`, `Tags`, `NoteTags`, `Notifications`, `AuditLogs`, `NoteVersions`, `Wallets`, `WalletMembers`, `WalletCategories`, `WalletTransactions`, `WalletTransfers`, `WalletAuditLogs`.

Important relationships:

- User owns notes, refresh tokens and profile-linked activity.
- Note owns todos/comments/versions and has many-to-many tags through `NoteTag`.
- NoteShare links a note to a user with a `NotePermission`.
- Wallet has members, categories, transactions, transfers and wallet audit logs.
- WalletTransaction optionally references a category and creator user.
- WalletTransfer connects two wallets and a creator user.

Migrations are in `src/SharedNote.Infrastructure/Data/Migrations`; the latest migration currently adds wallet audit logs. PostgreSQL is the expected database.

## 11. Response and error handling

Success wrapper:

```json
{ "data": {}, "message": "..." }
```

Paged response shape generally contains `items`, `page`, `pageSize`, `totalItems`, `totalPages`.

Errors are `ProblemDetails`:

```json
{
  "status": 422,
  "title": "Validation failed",
  "detail": "...",
  "instance": "/api/...",
  "traceId": "..."
}
```

Known status mapping: 401 unauthorized, 403 forbidden, 404 not found, 409 conflict, 422 validation, 500 unexpected server error. Frontend API client should preserve `status`, `title`, `detail`, field errors and `traceId`.

## 12. Frontend implementation guidance

- Centralize an HTTP client with base URL, Bearer injection, refresh-token retry and logout on unrecoverable 401.
- Model enum values as numeric values or map them explicitly; backend currently serializes standard ASP.NET JSON enums unless configured otherwise.
- Keep date serialization ISO-8601 and normalize UTC at the API boundary.
- Use route-level permission guards for note and wallet actions, but always handle backend 401/403.
- Treat note delete/archive/restore and wallet category delete as state transitions, not necessarily physical deletes.
- Use pagination metadata for notes, transactions and audit logs; preserve filters in URL/query state.
- Wallet balances and transaction amounts are decimal values; format by currency and avoid client-side floating-point mutation.
- Show server validation messages by field where possible, and a global toast/banner for `detail`.
- Swagger is the first place to verify exact JSON casing and response wrappers when generating typed frontend clients.

## 13. Potential integration risks to verify before frontend generation

1. Exact `AuthResponse` field names and whether refresh token is returned in JSON or cookie.
2. Exact query parameters and return shapes for note/todo list endpoints.
3. Whether JSON enum serialization is numeric or string in the current runtime configuration.
4. Exact status codes for successful delete/action endpoints (some controllers return `NoContent`, others wrapped responses).
5. CORS configuration is not visible in `Program.cs`; configure it if frontend runs on another origin.
6. `appsettings.json` contains a development database password; move credentials to user secrets/environment variables before sharing/deployment.

## 14. Recommended frontend domain modules

`auth`, `users`, `notes`, `todos`, `comments`, `sharing`, `notifications`, `wallets`, `wallet-members`, `wallet-categories`, `wallet-transactions`, `wallet-transfers`, `wallet-statistics`, `wallet-audit-logs`.

Each module should have API functions, request/response types, query-state helpers, and permission-aware UI actions.
