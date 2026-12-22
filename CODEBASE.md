# SharedNote Codebase Guide

> **Cập nhật lần cuối:** `2026-12-18` · **Phạm vi:** Full-stack (.NET 9 Web API + PostgreSQL + React 18 SPA + Trợ lý AI SH + Báo cáo Tổng quan).
>
> Tài liệu này là bản đồ nguồn sự thật (source of truth) hợp nhất toàn bộ codebase tại thư mục gốc, thay thế cho phần backend cũ trong `BACKEND_MEMORY.md` (`2026-09-29`). Nếu có sai khác giữa tài liệu và mã nguồn thực tế, ưu tiên mã nguồn trong `src/` và `frontend/src/`. Snapshot đồ thị AST `graphify-out/GRAPH_REPORT.md` hiện ghi nhận trạng thái ngày `2026-12-02` (trước khi bổ sung Trợ lý SH và mục Báo cáo Tổng quan).

---

## 1. Tổng quan & Tech Stack

**SharedNote** là ứng dụng web quản lý ghi chú cộng tác, danh sách công việc (To-do + lịch + nhắc việc), chia sẻ phân quyền, ví tài chính cá nhân/nhóm, chuyển tiền nội bộ, báo cáo tổng quan kèm xuất CSV/PNG và trợ lý AI nội bộ **SH** (linh vật Dino, hỗ trợ chat + giọng nói, chỉ đọc DB, điều hướng và điền bản nháp).

### Backend (`SharedNote.sln` · `.NET 9`)
- **Framework:** ASP.NET Core Web API (`net9.0`, `Nullable` + `ImplicitUsings` enabled)
- **CSDL & ORM:** PostgreSQL + Entity Framework Core `9.0.0` (`Npgsql.EntityFrameworkCore.PostgreSQL 9.0.0`)
- **Validation & Lỗi:** `FluentValidation 12.1.1` (`ValidationFilter` trả HTTP `422`), RFC 7807 `ProblemDetails` (`GlobalExceptionHandler`)
- **Xác thực:** JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer 9.0.19`) + Refresh Token xoay vòng
- **API Docs:** Swashbuckle Swagger (`Swashbuckle.AspNetCore 6.6.2`, `/swagger` trong Development)
- **Dịch vụ ngoài & Background:** Brevo REST (`BrevoEmailSender`), Google Gemini REST (`GeminiShAgentService`, `GeminiVoiceDraftService`), `TodoReminderHostedService`
- **Kiểm thử:** xUnit `2.9.2`, `Microsoft.NET.Test.Sdk 17.12.0`, `coverlet.collector 6.0.2`

### Frontend (`frontend/` · React SPA)
- **Core:** React `18.3.1`, TypeScript `~5.6.2`, Vite `^6.0.5`
- **Routing & State:** `react-router-dom ^7.1.1`, `@tanstack/react-query ^5.59.0`, `axios ^1.7.9`
- **UI & Motion:** `lucide-react ^0.468.0`, `framer-motion ^11.15.0`, CSS hệ thống (`frontend/src/styles/globals.css`), đồ thị SVG thuần (không dùng thư viện chart ngoài)

### Deploy & Hạ tầng
- **Container:** [Dockerfile](Dockerfile) multi-stage (`dotnet/sdk:9.0` build/publish → `dotnet/aspnet:9.0`, cổng `10000` qua `ASPNETCORE_HTTP_PORTS=10000`)
- **CORS:** Cho phép `localhost:5173` / `127.0.0.1:5173` trong Development và `Frontend:Origin` trên Production (Render)

---

## 2. Lệnh chạy, Build, Test & Cấu hình

Chạy từ thư mục gốc `D:\Study\DACN\SharedNote` (Windows PowerShell 5.1 dùng `;`, không dùng `&&`):

| Tác vụ | Lệnh | Ghi chú |
|---|---|---|
| Build toàn bộ Backend | `dotnet build SharedNote.sln` | Có thể thêm `--no-restore -v minimal` |
| Chạy Unit Tests Backend | `dotnet test tests\SharedNote.UnitTests\SharedNote.UnitTests.csproj --no-restore --verbosity minimal` | Bộ test hiện tại: 118/118 test xanh |
| Chạy Backend API | `dotnet run --project src\SharedNote.API\SharedNote.API.csproj` | Đọc cấu hình từ `appsettings.json` + secrets/env |
| Cài gói Frontend | `Push-Location frontend; npm install; Pop-Location` | — |
| Dev server Frontend | `Push-Location frontend; npm run dev; Pop-Location` | Vite mặc định cổng `5173` |
| Build Production Frontend | `Push-Location frontend; npm run build; Pop-Location` | Chạy `tsc -b && vite build` |

### Biến cấu hình & Secrets (không bao giờ commit giá trị thật)
- Backend (`appsettings.json` / User Secrets ID `0c7862ce-1030-4aea-844a-a1e71a77aa23` / ENV):
  - `ConnectionStrings:DefaultConnection` (PostgreSQL)
  - `Jwt:Issuer` (`SharedNote.Api`), `Jwt:Audience` (`SharedNote.Client`), `Jwt:SecretKey`, `Jwt:AccessTokenExpirationMinutes` (`15`), `Jwt:RefreshTokenExpirationDays` (`7`)
  - `Email:Provider` (`Brevo`), `Email:ApiKey`, `Email:FromEmail`, `Email:FromName`
  - `AI:Provider` (`Gemini`), `AI:ApiKey` (mặc định placeholder `SET_VIA_USER_SECRETS_OR_ENV`), `AI:Model` (`gemini-3.5-flash`), `AI:ThinkingLevel` (`minimal`)
  - `Frontend:Origin`, `Database:ApplyMigrationsOnStartup` (`false`)
- Frontend (`frontend/.env*`):
  - `VITE_API_BASE_URL` (mặc định `https://localhost:7264/api`)

---

## 3. Kiến trúc & Bản đồ thư mục

Backend tuân thủ **Clean Architecture** một chiều: `SharedNote.Domain` ← `SharedNote.Application` ← `SharedNote.Infrastructure` ← `SharedNote.API` (báo cáo `graphify-out/GRAPH_REPORT.md` xác nhận 0 import cycles; God Nodes trung tâm gồm `User`, `Note`, `Wallet`, `Todo`, `WalletTransaction`, `AppDbContext`).

```text
SharedNote/
├── CODEBASE.md                               # Tài liệu bản đồ codebase chính (file này)
├── BACKEND_MEMORY.md / PROJECT_WORKFLOW.md   # Tài liệu nền tảng & quy trình multi-skill
├── Dockerfile                                # Build & runtime image cho SharedNote.API
├── SharedNote.sln                            # Solution .NET 9 (4 src + 2 test projects)
├── database/                                 # Script/backup SQL cục bộ (đã chặn bởi .gitignore)
├── graphify-out/                             # Knowledge graph AST (graph.json, graph.html, GRAPH_REPORT.md)
│
├── src/
│   ├── SharedNote.Domain/
│   │   ├── Entities/                         # 16 domain entities (Notes, Todos, Wallets, Auth, Audit...)
│   │   ├── Enums/                            # 6 enums nghiệp vụ (Permission, Role, Priority, Type...)
│   │   ├── Exceptions/ / Constants/ / ValueObjects/
│   │
│   ├── SharedNote.Application/
│   │   ├── Authorization/                    # NoteAccessService, WalletAccessService
│   │   ├── Common/                           # ApiResponse<T>, PagedResult, Exceptions, Helpers
│   │   ├── DTOs/                             # Auth, Users, Notes, Todos, Comments, Sharing, Notifications, Wallets, Reports, Ai
│   │   ├── Interfaces/                       # IUnitOfWork, repositories & service contracts
│   │   ├── Services/                         # Auth, Notes, Todos, Sharing, Comments, Notifications, Wallets, Audit, Ai/VoiceDraftFallbackParser
│   │   ├── Validators/                       # FluentValidation validators
│   │   └── Extensions/                       # AddApplication()
│   │
│   ├── SharedNote.Infrastructure/
│   │   ├── Data/                             # AppDbContext & Migrations/ (8 migrations)
│   │   ├── Configurations/                   # EF Core Fluent API EntityTypeConfigurations
│   │   ├── Repositories/                     # Repository implementations
│   │   ├── Authentication/ & Security/       # JWT generator & password hasher
│   │   ├── Services/                         # BrevoEmailSender, ReportService, GeminiShAgentService, GeminiVoiceDraftService, ShAgentDataService, TodoReminderHostedService
│   │   └── Extensions/                       # AddInfrastructure()
│   │
│   └── SharedNote.API/
│       ├── Controllers/                      # 16 REST controllers
│       ├── Middleware/                       # GlobalExceptionHandler & logging
│       ├── Extensions/ / Services/ / Swagger/
│       └── Program.cs                        # Pipeline CORS, Auth, ValidationFilter, Swagger, DI
│
├── tests/
│   ├── SharedNote.UnitTests/Services/        # ShAgentTests.cs, VoiceDraftFallbackParserTests.cs
│   └── SharedNote.IntegrationTests/
│
└── frontend/
    ├── public/mascots/                       # Sprite Dino chính thức (dino-directions.webp, dino-reactions.webp)
    └── src/
        ├── app/App.tsx                       # Router, AuthGuard, Shell, Global Search, nhúng ShAgentWidget
        ├── components/ui.tsx                 # UI primitives (Button, Card, SlidingNumber, PageHeader...)
        ├── lib/                              # apiClient.ts (single-flight refresh), authStorage.ts, format.ts, types.ts
        ├── styles/globals.css                # Hệ thống token màu Đen - Xanh Neon - Trắng - Đỏ
        └── features/
            ├── auth/pages.tsx                # Đăng nhập, đăng ký, xác thực/quên mật khẩu
            ├── dashboard/                    # DashboardAllWalletsPage, OverviewReportsSection, ReportCharts, reportExport, reportTypes
            ├── notes/pages.tsx               # Danh sách, chi tiết ghi chú, thùng rác
            ├── todos/TodosPage.tsx           # Lịch & quản lý công việc
            ├── wallets/                      # WalletsPage, WalletDetailPage, WalletSettingsPage
            ├── notifications/NotificationsPage.tsx
            ├── profile/ProfilePage.tsx
            └── ai-agent/                     # ShAgentWidget, ShDinoMascot, LiquidVoiceOrb, useVoiceRecognition, pageContext, VoiceEvidenceBanner, evidenceStorage, types
```

---

## 4. Mô hình dữ liệu, Enums & Migrations

### Thực thể trong `AppDbContext` (`src/SharedNote.Domain/Entities`)
`User`, `RefreshToken`, `Note`, `NoteShare`, `NoteTag`, `NoteVersion`, `Tag`, `Todo`, `Comment`, `Notification`, `AuditLog`, `Wallet`, `WalletMember`, `WalletTransaction`, `WalletTransfer`, `WalletAuditLog`.

### Bảng quy ước Enum (`src/SharedNote.Domain/Enums`)

| Enum | Giá trị số thực tế |
|---|---|
| `NotePermission` | `Viewer = 1`, `Commenter = 2`, `Editor = 3` |
| `WalletMemberRole` | `Owner = 1`, `Editor = 2`, `Viewer = 3` |
| `TodoPriority` | `Low = 1`, `Medium = 2`, `High = 3`, `Urgent = 4` |
| `WalletTransactionType` | `Income = 1`, `Expense = 2` |
| `NotificationType` | `NoteShared = 1`, `PermissionChanged = 2`, `ShareRevoked = 3`, `CommentAdded = 4`, `TodoDueSoon = 5`, `TodoOverdue = 6`, `BudgetWarning = 7`, `BudgetExceeded = 8` |
| `AuditAction` | Notes (`1..5`), Shares (`10..12`), Todos (`20..24`), Comments (`30..32`) |

### Migrations (`src/SharedNote.Infrastructure/Data/Migrations`)
`InitialCreate` → `AddAuditLogDetails` → `AddManageWallets` → `AddWalletConcurrencyToken` → `AddWalletTransfers` → `AddWalletAuditLogs` → `AddNotificationTargets` → `AddNoteExpiresAtDropIsArchived`.

**Quy ước dữ liệu quan trọng:**
- Toàn bộ khóa chính là `Guid`; mốc thời gian lưu/xử lý theo **UTC** (client truyền `tzOffsetMinutes`, mặc định `-420` cho UTC+7 khi tính báo cáo).
- `Note` và `Comment` dùng xóa mềm (`DeletedAt`); `Note.DeletedAt != null` nằm trong Thùng rác và có thể khôi phục/xóa vĩnh viễn.
- `Wallet.Version` là concurrency token khi cập nhật số dư theo Unit of Work; ví có thể bật/tắt `AllowNegativeBalance` và đặt `MonthlyBudget`.

---

## 5. Bản đồ REST API (`src/SharedNote.API/Controllers`)

Hầu hết endpoint đều yêu cầu `[Authorize]` (trừ `/api/auth/*`). Chuẩn trả về phổ biến là `ApiResponse<T> { data, message }` (hoặc `PagedResult`/list tùy endpoint). Frontend đính kèm `Authorization: Bearer <accessToken>` và tự động **single-flight refresh** khi gặp `401` tại [apiClient.ts](frontend/src/lib/apiClient.ts).

| Nhóm | Route gốc | Endpoints chính |
|---|---|---|
| **Auth** (`AuthController`) | `/api/auth` | `POST register`, `login`, `refresh`, `logout`, `email-verification/send`, `email-verification/verify`, `forgot-password/send`, `forgot-password/reset` |
| **User** (`UserController`) | `/api/users` | `GET me`, `PUT me`, `PUT me/password` |
| **Notes** (`NotesController`) | `/api/notes` | `GET`, `POST`, `GET {id}`, `PUT {id}`, `DELETE {id}`, `DELETE {id}/hide`, `POST {id}/pin`, `POST {id}/unpin`, `POST {id}/restore`, `DELETE {id}/permanent`, `GET trash` |
| **Sharing** (`SharingController`) | `/api/notes/{noteId}/shares` | `GET`, `POST`, `PUT {userId}`, `DELETE {userId}` |
| **Todos** (`TodosController`) | `/api` | `GET/POST notes/{noteId}/todos`, `GET/PUT/DELETE todos/{id}`, `GET todos/calendar`, `PATCH todos/{id}/complete`, `PATCH todos/{id}/uncomplete` |
| **Comments** (`CommentsController`) | `/api` | `GET/POST notes/{noteId}/comments`, `PUT/DELETE comments/{id}` |
| **Notifications** (`NotificationsController`) | `/api/notifications` | `GET`, `PATCH {id}/read` |
| **Search** (`SearchController`) | `/api/search` | `GET` (tìm kiếm tổng hợp theo người dùng hiện tại) |
| **Reports** (`ReportsController`) | `/api/reports` | `GET overview` (tham số: `period=week\|month\|year\|custom`, `fromDate`, `toDate`, `walletId`, `tzOffsetMinutes`) |
| **Wallets** (`WalletsController`) | `/api/wallets` | `GET`, `POST`, `GET {id}`, `PUT {id}`, `DELETE {id}`, `DELETE {id}/hide` |
| **Wallet Members** (`WalletMembersController`) | `/api/wallets/{walletId}/members` | `GET`, `POST`, `PUT {userId}`, `DELETE {userId}` |
| **Transactions** (`WalletTransactionsController`) | `/api/wallets/{walletId}/transactions` | `GET`, `GET {id}`, `GET export.csv`, `POST`, `PUT {id}`, `DELETE {id}` |
| **Transfers** (`WalletTransfersController`) | `/api` | `POST wallet-transfers`, `GET wallets/{walletId}/transfers`, `GET wallet-transfers/{id}` |
| **Wallet Stats** (`WalletStatisticsController`) | `/api/wallets/{walletId}` | `GET statistics`, `GET dashboard` |
| **Wallet Audit** (`WalletAuditLogsController`) | `/api/wallets/{walletId}/audit-logs` | `GET` |
| **AI & SH** (`AiAgentController`) | `/api/ai` | `POST chat` (Trợ lý SH đầy đủ), `POST voice-draft` (bóc tách bản nháp giọng nói) |

---

## 6. Frontend Routes, Giao diện & Báo cáo Tổng quan

### Routes (`frontend/src/app/App.tsx`)
- Công khai: `/login`, `/register`
- Bảo vệ qua `AuthGuard` + `Shell`:
  - `/dashboard` (**Tổng quan**: KPI ví, ghi chú gần đây link trực tiếp `/notes/:noteId`, giao dịch gần đây link tới `/wallets/:walletId?tx=:txId`)
  - `/dashboard?tab=reports` (**Báo cáo Tổng quan**: 4 tab `Giao dịch`, `Ví`, `Công việc (Todo)`, `Ghi chú`; lọc `Theo tuần`, `Theo tháng`, `Theo năm`, `Tùy chọn` và lọc theo ví; biểu đồ cột/tròn SVG trong `ReportCharts.tsx`; xuất CSV + ảnh PNG DPI cao qua `reportExport.ts`)
  - `/notes`, `/notes/:noteId`, `/notes/trash`
  - `/todos`
  - `/wallets`, `/wallets/:walletId`, `/wallets/:walletId/settings?tab=members|transfers|audit`
  - `/notifications`, `/profile`

### Hệ màu chủ đạo (`frontend/src/styles/globals.css`)
- Nền chính đen than (`#0c0c0c`), nhấn xanh neon (`#c6ff3d`), chữ/nền sáng trắng (`#ffffff`), cảnh báo/chi phí đỏ (`#f87171`).

---

## 7. Trợ lý AI SH (Dino Mascot) & Ranh giới An toàn

### Luồng xử lý End-to-End
1. **UI (`frontend/src/features/ai-agent/`):**
   - `ShAgentWidget.tsx` hiển thị linh vật Dino (`ShDinoMascot.tsx` dùng spritesheet `dino-directions.webp` / `dino-reactions.webp` và `LiquidVoiceOrb.tsx` khi nhập giọng nói via Web Speech API `useVoiceRecognition.ts`).
   - Tự động gửi kèm `pageContext` từ `pageContext.ts` (`currentPath`, `pageTitle`, `activeEntityType`, `activeEntityId`, `activeTab`) để SH biết trang đang mở.
   - Khi nhận `ShAgentUiAction` (`type !== "none"`), widget điều hướng tới `navigatePath` đã kiểm tra whitelist (`isSafeInternalRoute`) và truyền `aiDraft` qua `location.state`; các trang đích hiển thị `VoiceEvidenceBanner` để người dùng tự rà soát trường thiếu rồi bấm **Lưu**.
2. **Backend (`GeminiShAgentService.cs` + `ShAgentDataService.cs` + `VoiceDraftFallbackParser.cs`):**
   - **Tầng chặn trước (`guard`):** Từ chối ngay yêu cầu xem dữ liệu user khác / `PasswordHash` / SQL thô (`IsCrossUserOrSecretProbe`), lệnh xóa/thu hồi/dọn thùng rác (`IsDisallowedDeleteCommand`), và yêu cầu ngoài phạm vi SharedNote (`IsOffTopicRequest`).
   - **Chế độ LLM (`Gemini 2.5 Flash`):** Nạp `currentPageSnapshot` từ DB theo `currentUserId` và cung cấp **16 tool chỉ đọc** (`get_my_profile`, `list_notes`, `get_note_detail`, `list_trash_notes`, `list_note_shares`, `list_todos`, `list_note_comments`, `list_notifications`, `list_wallets`, `list_wallet_transactions`, `get_wallet_statistics`, `get_overview_report`, `list_wallet_transfers`, `list_wallet_members`, `list_wallet_audit_logs`, `global_search`), **1 tool đánh dấu hoàn thành/chưa hoàn thành công việc trực tiếp** (`set_todos_completion` — hỗ trợ nhiều công việc cùng lúc theo quyền `Owner`/`Editor`), cùng 1 tool UI `prepare_ui_action` (điều hướng & điền nháp cho mọi thao tác tạo/sửa khác).
   - **Chế độ dự phòng nội bộ (`RunOfflineFallbackAsync`):** Chạy khi chưa cấu hình `AI:ApiKey` hoặc Gemini lỗi. Phân tách rõ câu hỏi đọc DB (`HandleOfflineReadQueryAsync` + `FormatOfflineReadReply` định dạng tiếng Việt sạch, không xuất JSON thô hay UUID), lệnh đánh dấu hoàn thành công việc trực tiếp (`toggle_todo` → `SetTodosCompletionAsync`), và lệnh điều hướng/điền nháp (`VoiceDraftFallbackParser.Parse` + `ValidateOwnedOrAccessibleTargetAsync` + `Choices` chọn nhanh ví/ghi chú khi thiếu đích).

**Nguyên tắc bất biến của SH:**
1. **Đọc DB + Điều hướng + Điền nháp (ngoại lệ duy nhất: tích hoàn thành/chưa hoàn thành công việc)** — chỉ `set_todos_completion` được phép cập nhật trạng thái hoàn thành của công việc thuộc quyền chỉnh sửa; mọi thao tác tạo mới/chỉnh sửa nội dung chỉ điền nháp, và tuyệt đối không xóa bản ghi.
2. **Không đoán giá trị ngầm** — trường người dùng chưa nói (ví dụ loại Thu/Chi trong giao dịch) phải giữ `null` và báo thiếu trên form.
3. **Cô lập đa người dùng tuyệt đối** — mọi truy vấn luôn lọc theo JWT `currentUserId` và kiểm tra quyền sở hữu/chia sẻ.
4. **Không lộ nội bộ** — loại bỏ đường dẫn nội bộ và UUID khỏi nội dung chat trả lời người dùng.

---

## 8. Quyết định Kiến trúc chính (ADRs ngắn gọn)

- **ADR-01 — Clean Architecture + PostgreSQL + Concurrency Token:** Tách `Domain / Application / Infrastructure / API` giúp giữ rule phân quyền và logic ví/tài chính độc lập với EF Core; sử dụng `Wallet.Version` và giao dịch Unit of Work để tránh sai lệch số dư đồng thời.
- **ADR-02 — Single-flight JWT Refresh trên Axios:** Dùng biến khóa `refreshPromise` dùng chung trong [apiClient.ts](frontend/src/lib/apiClient.ts) để các request song song hết hạn token chỉ gửi 1 request `/api/auth/refresh`, tránh thu hồi nhầm refresh token.
- **ADR-03 — SH Agent Hybrid (Tool-calling + Deterministic Fallback):** Luôn ưu tiên Gemini tool-calling nhưng vẫn bảo đảm hoạt động chính xác cho các luồng tra cứu/nháp tiếng Việt cốt lõi thông qua `VoiceDraftFallbackParser` khi không có API key hoặc mất kết nối LLM.
- **ADR-04 — Báo cáo Tổng quan SVG thuần + Export phía Client:** Dùng SVG thuần (`ReportCharts.tsx`) và tạo CSV/PNG trực tiếp trên browser (`reportExport.ts`) thay vì kéo thêm thư viện chart lớn, giữ bundle gọn nhẹ và đồng bộ tuyệt đối với bảng màu `#0c0c0c / #c6ff3d / #f87171`.

---

## 9. Lưu ý vận hành, Gotchas & Kiểm thử

- **Khi `AI:ApiKey` là `SET_VIA_USER_SECRETS_OR_ENV`:** SH vẫn hoạt động bình thường nhờ bộ phân tích/trả lời nội bộ, nhưng để dùng khả năng suy luận ngôn ngữ tự nhiên đầy đủ của Gemini cần nạp API key thật qua `dotnet user-secrets` hoặc biến môi trường `AI__ApiKey`.
- **Thư mục `database/`:** Đã được liệt kê trong `.gitignore` (`/database/`); không commit dữ liệu dump SQL lên GitHub.
- **Chạy `dotnet build` / `dotnet test` trên máy hiện tại:** Nếu môi trường sandbox chặn truy cập cache NuGet bên ngoài workspace (`D:\DevCache\nuget\packages`), cần chạy lệnh `dotnet` ngoài sandbox; các file kiểm thử trọng tâm nằm tại [ShAgentTests.cs](tests/SharedNote.UnitTests/Services/ShAgentTests.cs) và [VoiceDraftFallbackParserTests.cs](tests/SharedNote.UnitTests/Services/VoiceDraftFallbackParserTests.cs).
- **Kỷ luật chỉnh sửa (`ponytail` + `context-engineering`):** Giữ thay đổi tối giản đúng phạm vi yêu cầu, không tạo abstraction dư thừa, luôn cập nhật test hồi quy cho parser/quyền truy cập, và làm mới `CODEBASE.md` / `graphify-out/` khi thêm controller, entity hoặc route mới.
