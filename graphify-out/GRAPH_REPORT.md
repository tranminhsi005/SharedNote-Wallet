# Graph Report - SharedNote  (2026-12-02)

## Corpus Check
- 296 files · ~61,782 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 9 file(s) not represented in the graph (top: (none) 4, .zst 1, .zip 1)

## Summary
- 2051 nodes · 5557 edges · 108 communities (93 shown, 15 thin omitted)
- Extraction: 89% EXTRACTED · 11% INFERRED · 0% AMBIGUOUS · INFERRED: 635 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Wallet Access & Transfers
- Wallet Statistics & Models
- User Profile & Auth Checks
- Comments REST Controller
- Notes Lifecycle & Conflicts
- Resource Delete & Hide Endpoints
- Wallet Audit Log Queries
- Application Services Core
- .NET 9 & NuGet Stack
- Note RBAC Access Control
- Architecture & API Docs
- React SPA Dependencies
- Background Worker & Errors
- JWT & Security Infrastructure
- Repositories & EF Core Layer
- API Middleware & Contracts
- Note Domain Entity
- Shared UI Primitives
- EF Fluent Configurations
- User Domain Entity
- Module Cluster 20
- Module Cluster 21
- Module Cluster 22
- Module Cluster 23
- Module Cluster 24
- Module Cluster 25
- Module Cluster 26
- Module Cluster 27
- Module Cluster 28
- Module Cluster 29
- Module Cluster 30
- Module Cluster 31
- Module Cluster 32
- Module Cluster 33
- Module Cluster 34
- Module Cluster 35
- Module Cluster 36
- Module Cluster 37
- Module Cluster 38
- Module Cluster 39
- Module Cluster 40
- Module Cluster 41
- Module Cluster 42
- Module Cluster 43
- Module Cluster 44
- Module Cluster 45
- Module Cluster 46
- Module Cluster 47
- Module Cluster 48
- Module Cluster 49
- Module Cluster 50
- Module Cluster 51
- Module Cluster 52
- Module Cluster 53
- Module Cluster 54
- Module Cluster 55
- Module Cluster 56
- Module Cluster 57
- Module Cluster 58
- Module Cluster 59
- Module Cluster 60
- Module Cluster 61
- Module Cluster 62
- Module Cluster 63
- Module Cluster 64
- Module Cluster 65
- Module Cluster 66
- Module Cluster 67
- Module Cluster 68
- Module Cluster 69
- Module Cluster 70
- Module Cluster 71
- Module Cluster 72
- Module Cluster 73
- Module Cluster 74
- Module Cluster 75
- Module Cluster 76
- Module Cluster 77
- Module Cluster 78
- Module Cluster 79
- Module Cluster 80
- Module Cluster 81
- Module Cluster 82
- Module Cluster 83
- Module Cluster 84
- Module Cluster 85
- Module Cluster 86
- Module Cluster 87
- Module Cluster 88
- Module Cluster 89
- Module Cluster 90
- Module Cluster 91
- Module Cluster 92
- Module Cluster 93
- Module Cluster 94
- Module Cluster 95
- Module Cluster 96
- Module Cluster 97
- Module Cluster 98
- Module Cluster 99
- Module Cluster 100
- Module Cluster 101
- Module Cluster 102
- Module Cluster 103
- Module Cluster 104
- Module Cluster 105

## God Nodes (most connected - your core abstractions)
1. `SharedNote.Domain.Entities` - 76 edges
2. `User` - 68 edges
3. `Note` - 60 edges
4. `AppDbContext` - 56 edges
5. `SharedNote.Domain.Enums` - 52 edges
6. `SharedNote.Application.Interfaces.Repositories` - 50 edges
7. `Wallet` - 47 edges
8. `Todo` - 40 edges
9. `NotFoundException` - 37 edges
10. `WalletTransaction` - 36 edges

## Surprising Connections (you probably didn't know these)
- `Notes` --references--> `Note`  [EXTRACTED]
  src/SharedNote.Infrastructure/Data/AppDbContext.cs → src/SharedNote.Domain/Entities/Note.cs
- `Users` --references--> `User`  [EXTRACTED]
  src/SharedNote.Infrastructure/Data/AppDbContext.cs → src/SharedNote.Domain/Entities/User.cs
- `Wallets` --references--> `Wallet`  [EXTRACTED]
  src/SharedNote.Infrastructure/Data/AppDbContext.cs → src/SharedNote.Domain/Entities/Wallet.cs
- `SharedNote Frontend/Backend Codebase Memory` --semantically_similar_to--> `SharedNote Backend Memory`  [INFERRED] [semantically similar]
  frontend-backend-codebase-memory.md → BACKEND_MEMORY.md
- `Axios Client and AuthStorage Implementation` --semantically_similar_to--> `Centralized Single-Flight Refresh API Client Spec`  [INFERRED] [semantically similar]
  FRONTEND_MEMORY.md → FRONTEND_BUILD_PROMPT.md

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **SharedNote .NET 9 Clean Architecture** — backend_memory_sharednote_api, backend_memory_sharednote_application, backend_memory_sharednote_domain, backend_memory_sharednote_infrastructure, backend_memory_appdbcontext [EXTRACTED 1.00]
- **SharedNote React SPA Architecture** — frontend_index_html, frontend_memory_stack, frontend_memory_app_shell, frontend_memory_api_client, frontend_memory_ui_primitives [EXTRACTED 1.00]
- **Multi-Skill Engineering Orchestration** — project_workflow_superpowers, project_workflow_agent_skills, project_workflow_ponytail, project_workflow_ui_ux_pro_max, project_workflow_graphify [EXTRACTED 1.00]

## Communities (108 total, 15 thin omitted)

### Community 0 - "Wallet Access & Transfers"
Cohesion: 0.08
Nodes (9): IWalletAccessService, WalletAccessService, NotFoundException, IWalletRepository, IWalletTransactionRepository, INotificationWriter, WalletTransactionService, WalletRepository (+1 more)

### Community 1 - "Wallet Statistics & Models"
Cohesion: 0.05
Nodes (36): SharedNote.Application.DTOs.Wallets.Statistics, SharedNote.Application.Validators.Wallets.Statistics, SharedNote.Application.Common.Models.Wallets, WalletStatisticsController, MonthlyWalletStatisticsData, Expense, Income, Month (+28 more)

### Community 2 - "User Profile & Auth Checks"
Cohesion: 0.06
Nodes (26): SharedNote.Application.Validators.Users, SharedNote.Application.DTOs.Users, UserController, UnauthorizedException, ChangePasswordRequest, CurrentPassword, NewPassword, UpdateProfileRequest (+18 more)

### Community 3 - "Comments REST Controller"
Cohesion: 0.09
Nodes (10): CommentsController, NotesController, SharingController, TodosController, WalletMembersController, WalletsController, ApiResponse, Data (+2 more)

### Community 4 - "Notes Lifecycle & Conflicts"
Cohesion: 0.11
Nodes (4): ConflictException, IWalletMemberRepository, INoteService, WalletMemberRepository

### Community 6 - "Wallet Audit Log Queries"
Cohesion: 0.05
Nodes (36): GetWalletAuditLogsRequest, Action, EntityType, FromDate, Page, PageSize, ToDate, WalletAuditLogPagedResponse (+28 more)

### Community 7 - "Application Services Core"
Cohesion: 0.08
Nodes (14): SharedNote.Application.Constants, SharedNote.Application.Services.Todos, SharedNote.Application.Services.Users, SharedNote.Application.Services.WalletsAuditLogs, SharedNote.Application.Services.Wallets, SharedNote.Application.Services.Audit, SharedNote.Application.Services.Notifications, SharedNote.Application.DTOs.Wallets (+6 more)

### Community 8 - ".NET 9 & NuGet Stack"
Cohesion: 0.06
Nodes (33): FluentValidation (12.1.1), Microsoft.AspNetCore.Authentication.JwtBearer (9.0.19), Microsoft.AspNetCore.OpenApi (9.0.11), Microsoft.Extensions.DependencyInjection (9.0.19), Microsoft.Extensions.Identity.Core (9.0.19), Npgsql.EntityFrameworkCore.PostgreSQL (9.0.0), Swashbuckle.AspNetCore (6.6.2), Microsoft.NET.Sdk.Web (+25 more)

### Community 9 - "Note RBAC Access Control"
Cohesion: 0.10
Nodes (8): NoteAccessService, ForbiddenException, UpdateCommentRequest, Content, IUserRepository, CommentService, ICommentService, UserRepository

### Community 10 - "Architecture & API Docs"
Cohesion: 0.07
Nodes (39): EF Core AppDbContext and PostgreSQL Schema, SharedNote Backend Memory, JWT Authentication Contract, Notes and Sharing API Contract, ApiResponse and RFC 7807 ProblemDetails, SharedNote.API Presentation Layer, SharedNote.Application Layer, SharedNote.Domain Layer (+31 more)

### Community 11 - "React SPA Dependencies"
Cohesion: 0.07
Nodes (34): dependencies, axios@^1.7.9, framer-motion@^11.15.0, lucide-react@^0.468.0, react@^18.3.1, react-dom@^18.3.1, react-router-dom@^7.1.1, @tanstack/react-query@^5.59.0 (+26 more)

### Community 12 - "Background Worker & Errors"
Cohesion: 0.07
Nodes (7): SharedNote.Domain.Exceptions, GlobalExceptionHandler, IUnitOfWorkTransaction, DomainException, InvalidDomainOperationException, UnitOfWorkTransaction, TodoReminderHostedService

### Community 13 - "JWT & Security Infrastructure"
Cohesion: 0.08
Nodes (8): SharedNote.Infrastructure.Security, SharedNote.Application.Extensions, SharedNote.Infrastructure.Authentication, SharedNote.Application.Interfaces.Auth, SharedNote.API.Services, SharedNote.Infrastructure.Extensions, SharedNote.Infrastructure.Services, DependencyInjection

### Community 14 - "Repositories & EF Core Layer"
Cohesion: 0.18
Nodes (4): SharedNote.Application.Interfaces.Repositories, SharedNote.Infrastructure.Data, SharedNote.Domain.Entities, SharedNote.Infrastructure.Repositories

### Community 15 - "API Middleware & Contracts"
Cohesion: 0.13
Nodes (6): SharedNote.Application.Interfaces.Services, SharedNote.API.Middleware, SharedNote.Application.DTOs.WalletAuditLogs, SharedNote.Application.Common, SharedNote.API.Controllers, ApplicationAssemblyMarker

### Community 16 - "Note Domain Entity"
Cohesion: 0.06
Nodes (22): Note, Color, Comments, Content, CreatedAt, DeletedAt, ExpiresAt, HasRecurringReminder (+14 more)

### Community 17 - "Shared UI Primitives"
Cohesion: 0.26
Nodes (23): AssetIcon(), Card(), Empty(), ErrorBox(), Loading(), PageHeader(), SlidingNumber(), DashboardAllWalletsPage() (+15 more)

### Community 18 - "EF Fluent Configurations"
Cohesion: 0.11
Nodes (11): SharedNote.Domain.Constants, SharedNote.Infrastructure.Configurations, SharedNote.Infrastructure.Data.Configurations, DomainConstants, AuditLogConfiguration, NoteConfiguration, RefreshTokenConfiguration, UserConfiguration (+3 more)

### Community 19 - "User Domain Entity"
Cohesion: 0.07
Nodes (22): User, Address, AuditLogs, AvatarUrl, Comments, CreatedAt, DateOfBirth, Email (+14 more)

### Community 20 - "Module Cluster 20"
Cohesion: 0.10
Nodes (8): SharedNote.Application.Models.Notes, SharedNote.Application.Authorization, SharedNote.Application.DTOs.Wallets.Transactions, SharedNote.Domain.Enums, SharedNote.Application.Services.Sharing, SharedNote.Application.DTOs.Sharing, SharedNote.Application.Services.Notes, SharedNote.Application.Models

### Community 21 - "Module Cluster 21"
Cohesion: 0.10
Nodes (12): SharedUserResponse, CreatedAt, FullName, Permission, UpdatedAt, UserId, Username, INoteRepository (+4 more)

### Community 22 - "Module Cluster 22"
Cohesion: 0.10
Nodes (10): SharedNote.Application.Validators.Auth, SharedNote.Application.Validators.Wallets.Transactions, SharedNote.Application.Validators.Sharing, GetWalletAuditLogsRequestValidator, LoginRequestValidator, RefreshTokenRequestValidator, RegisterRequestValidator, ShareNoteRequestValidator (+2 more)

### Community 23 - "Module Cluster 23"
Cohesion: 0.13
Nodes (12): SharedNote.Application.DTOs.Auth, AuthResponse, AccessToken, ExpiresAt, RefreshToken, LoginRequest, Password, UsernameOrEmail (+4 more)

### Community 25 - "Module Cluster 25"
Cohesion: 0.08
Nodes (16): Wallet, AllowNegativeBalance, CreatedAt, Currency, CurrentBalance, Description, Id, InitialBalance (+8 more)

### Community 26 - "Module Cluster 26"
Cohesion: 0.09
Nodes (21): NoteFilter, IncludeShared, IsExpired, IsPinned, OwnerId, Page, PageSize, Search (+13 more)

### Community 27 - "Module Cluster 27"
Cohesion: 0.11
Nodes (10): AuthController, ResetPasswordRequest, Code, Email, NewPassword, SendEmailVerificationRequest, Email, VerifyEmailRequest (+2 more)

### Community 28 - "Module Cluster 28"
Cohesion: 0.11
Nodes (12): IRefreshTokenRepository, RefreshToken, CreatedAt, ExpiresAt, Id, ReplacedByTokenId, RevokedAt, TokenHash (+4 more)

### Community 30 - "Module Cluster 30"
Cohesion: 0.14
Nodes (4): InitialCreate, AddWalletTransfers, AddWalletAuditLogs, AppDbContextModelSnapshot

### Community 31 - "Module Cluster 31"
Cohesion: 0.21
Nodes (3): INoteAccessService, ITodoService, TodoService

### Community 32 - "Module Cluster 32"
Cohesion: 0.09
Nodes (15): Todo, CompletedAt, CreatedAt, Description, DueDate, Id, IsCompleted, Note (+7 more)

### Community 33 - "Module Cluster 33"
Cohesion: 0.10
Nodes (13): NoteTag, Note, NoteId, Tag, TagId, NoteTagConfiguration, AppDbContext, Notes (+5 more)

### Community 34 - "Module Cluster 34"
Cohesion: 0.12
Nodes (11): Button(), Pagination(), AuthPage(), handleRegisterSuccess(), handleSwitch(), AuthTabs(), ForgotPasswordForm(), LoginForm() (+3 more)

### Community 35 - "Module Cluster 35"
Cohesion: 0.21
Nodes (15): slideTransition, slideVariants, NoteCard(), api, client, authStorage, dateTime(), ApiResponse (+7 more)

### Community 36 - "Module Cluster 36"
Cohesion: 0.14
Nodes (5): AddAuditLogDetails, AddManageWallets, AddWalletConcurrencyToken, AddNotificationTargets, AddNoteExpiresAtDropIsArchived

### Community 37 - "Module Cluster 37"
Cohesion: 0.11
Nodes (12): SharedNote.Application.Validators.Notes, SharedNote.Application.DTOs.Notes, CreateNoteRequest, Color, Content, ExpiresAt, HasRecurringReminder, RecurrenceAt (+4 more)

### Community 38 - "Module Cluster 38"
Cohesion: 0.10
Nodes (20): NoteResponse, CanComment, CanEdit, CanManage, Color, Content, CreatedAt, ExpiresAt (+12 more)

### Community 39 - "Module Cluster 39"
Cohesion: 0.13
Nodes (11): SharedNote.Application.Validators.Wallets.Transfers, SharedNote.Application.DTOs.Wallets.Transfers, WalletTransfersController, CreateWalletTransferRequest, Amount, Description, FromWalletId, ToWalletId (+3 more)

### Community 40 - "Module Cluster 40"
Cohesion: 0.11
Nodes (18): compilerOptions, allowJs, allowSyntheticDefaultImports, esModuleInterop, forceConsistentCasingInFileNames, isolatedModules, jsx, lib (+10 more)

### Community 41 - "Module Cluster 41"
Cohesion: 0.15
Nodes (8): IEmailSender, INotificationRepository, IUnitOfWork, NotificationService, NotificationWriter, NotificationRepository, UnitOfWork, BrevoEmailSender

### Community 42 - "Module Cluster 42"
Cohesion: 0.11
Nodes (15): NoteAccessResult, CanComment, CanEdit, CanManage, CanRead, HasAccess, IsOwner, Permission (+7 more)

### Community 43 - "Module Cluster 43"
Cohesion: 0.12
Nodes (10): Comment, Content, CreatedAt, DeletedAt, Id, NoteId, UpdatedAt, UserId (+2 more)

### Community 44 - "Module Cluster 44"
Cohesion: 0.15
Nodes (4): SharedNote.Application.Services.Auth, EmailVerificationService, PendingCode, IEmailVerificationService

### Community 45 - "Module Cluster 45"
Cohesion: 0.12
Nodes (12): WalletTransaction, Amount, CreatedAt, CreatedByUserId, Description, Id, TransactionDate, Type (+4 more)

### Community 46 - "Module Cluster 46"
Cohesion: 0.12
Nodes (13): Notification, CommentId, CreatedAt, Id, IsRead, Message, NoteId, Title (+5 more)

### Community 47 - "Module Cluster 47"
Cohesion: 0.11
Nodes (17): AuditAction, ChangePermission, CompleteTodo, CreateComment, CreateNote, CreateTodo, DeleteComment, DeleteNote (+9 more)

### Community 48 - "Module Cluster 48"
Cohesion: 0.12
Nodes (12): NoteVersion, Content, CreatedAt, CreatedBy, CreatedByUser, Id, Note, NoteId (+4 more)

### Community 49 - "Module Cluster 49"
Cohesion: 0.12
Nodes (4): NoteDetailPage(), priorityLabel(), ShareDialog(), unwrapList()

### Community 50 - "Module Cluster 50"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 51 - "Module Cluster 51"
Cohesion: 0.12
Nodes (16): NoteListItemResponse, CanEdit, CanManage, Color, Content, CreatedAt, ExpiresAt, Id (+8 more)

### Community 52 - "Module Cluster 52"
Cohesion: 0.13
Nodes (12): GetWalletTransactionsRequest, FromDate, Keyword, MaxAmount, MinAmount, Page, PageSize, SortBy (+4 more)

### Community 53 - "Module Cluster 53"
Cohesion: 0.12
Nodes (16): WalletResponse, AllowNegativeBalance, CanManage, CreatedAt, Currency, CurrentBalance, Description, Id (+8 more)

### Community 54 - "Module Cluster 54"
Cohesion: 0.14
Nodes (11): IWalletTransferRepository, WalletTransfer, Amount, CreatedAt, CreatedByUserId, Description, FromWalletId, Id (+3 more)

### Community 55 - "Module Cluster 55"
Cohesion: 0.13
Nodes (12): SharedNote.Application.DTOs.Notifications, NotificationsController, NotificationResponse, CommentId, CreatedAt, Id, IsRead, Message (+4 more)

### Community 56 - "Module Cluster 56"
Cohesion: 0.19
Nodes (9): WalletMemberResponse, FullName, IsActive, JoinedAt, Role, UserId, Username, IWalletMemberService (+1 more)

### Community 57 - "Module Cluster 57"
Cohesion: 0.14
Nodes (11): NoteShare, CreatedAt, Id, Note, NoteId, Permission, UpdatedAt, User (+3 more)

### Community 58 - "Module Cluster 58"
Cohesion: 0.16
Nodes (6): SharedNote.Application.Validators.Comments, SharedNote.Application.DTOs.Comments, CreateCommentRequest, Content, CreateCommentRequestValidator, UpdateCommentRequestValidator

### Community 59 - "Module Cluster 59"
Cohesion: 0.15
Nodes (7): Tag, CreatedAt, Id, Name, NoteTags, TagConfiguration, Tags

### Community 60 - "Module Cluster 60"
Cohesion: 0.14
Nodes (14): TodoResponse, CompletedAt, CreatedAt, Description, DueDate, Id, IsCompleted, IsOverdue (+6 more)

### Community 61 - "Module Cluster 61"
Cohesion: 0.15
Nodes (8): WalletMember, Id, IsActive, JoinedAt, Role, UserId, WalletId, WalletMembers

### Community 62 - "Module Cluster 62"
Cohesion: 0.17
Nodes (10): IJwtTokenService, AccessTokenExpirationMinutes, JwtSettings, AccessTokenExpirationMinutes, Audience, Issuer, RefreshTokenExpirationDays, SecretKey (+2 more)

### Community 63 - "Module Cluster 63"
Cohesion: 0.17
Nodes (10): AuditLog, Action, CreatedAt, Details, EntityId, EntityType, Id, NoteId (+2 more)

### Community 64 - "Module Cluster 64"
Cohesion: 0.20
Nodes (6): WalletAuditLogsController, DependencyInjection, IWalletAuditLogService, AuditLogService, IAuditLogService, WalletAuditLogService

### Community 65 - "Module Cluster 65"
Cohesion: 0.17
Nodes (8): CreateWalletTransactionRequest, Amount, Description, TransactionDate, Type, WalletTransactionType, Expense, Income

### Community 66 - "Module Cluster 66"
Cohesion: 0.17
Nodes (12): WalletTransferResponse, Amount, CreatedAt, CreatedByName, CreatedByUserId, Description, FromWalletId, FromWalletName (+4 more)

### Community 67 - "Module Cluster 67"
Cohesion: 0.33
Nodes (9): App(), AuthGuard(), nav, PageMotion(), Shell(), LoginPage(), RegisterPage(), ProfilePage() (+1 more)

### Community 68 - "Module Cluster 68"
Cohesion: 0.27
Nodes (9): Select(), actionName(), entityName(), roleName(), unwrap(), WalletSettingsPage(), AuditLog, Transfer (+1 more)

### Community 69 - "Module Cluster 69"
Cohesion: 0.18
Nodes (7): SearchController, CurrentUserService, IsAuthenticated, UserId, ICurrentUserService, IsAuthenticated, UserId

### Community 71 - "Module Cluster 71"
Cohesion: 0.18
Nodes (11): CommentResponse, CanDelete, CanEdit, Content, CreatedAt, FullName, Id, NoteId (+3 more)

### Community 72 - "Module Cluster 72"
Cohesion: 0.18
Nodes (10): UpdateNoteRequest, Color, Content, ExpiresAt, HasRecurringReminder, RecurrenceAt, RecurrenceInterval, RecurrenceUnit (+2 more)

### Community 73 - "Module Cluster 73"
Cohesion: 0.18
Nodes (11): WalletTransactionResponse, Amount, CreatedAt, CreatedByName, CreatedByUserId, Description, Id, TransactionDate (+3 more)

### Community 74 - "Module Cluster 74"
Cohesion: 0.18
Nodes (8): UpdateWalletRequest, AllowNegativeBalance, Currency, Description, MonthlyBudget, Name, Type, UpdateWalletRequestValidator

### Community 75 - "Module Cluster 75"
Cohesion: 0.22
Nodes (3): SharedNote.Application.DTOs.Todos, SharedNote.Application.Validators.Todos, UpdateTodoRequestValidator

### Community 76 - "Module Cluster 76"
Cohesion: 0.24
Nodes (4): IRefreshTokenService, ExpirationDays, RefreshTokenService, ExpirationDays

### Community 77 - "Module Cluster 77"
Cohesion: 0.20
Nodes (9): NotificationType, BudgetExceeded, BudgetWarning, CommentAdded, NoteShared, PermissionChanged, ShareRevoked, TodoDueSoon (+1 more)

### Community 78 - "Module Cluster 78"
Cohesion: 0.22
Nodes (4): SharedNote.IntegrationTests, SharedNote.UnitTests, UnitTest1, UnitTest1

### Community 80 - "Module Cluster 80"
Cohesion: 0.28
Nodes (4): RegisterRequest, Email, Password, Username

### Community 81 - "Module Cluster 81"
Cohesion: 0.22
Nodes (8): NoteQuery, IsExpired, IsPinned, Page, PageSize, Search, SortBy, SortDirection

### Community 82 - "Module Cluster 82"
Cohesion: 0.22
Nodes (9): TodoQuery, FromDate, IsCompleted, IsOverdue, Priority, Search, SortBy, SortDirection (+1 more)

### Community 83 - "Module Cluster 83"
Cohesion: 0.22
Nodes (8): CreateWalletRequest, AllowNegativeBalance, Currency, Description, InitialBalance, MonthlyBudget, Name, Type

### Community 84 - "Module Cluster 84"
Cohesion: 0.22
Nodes (6): UpdateWalletMemberRoleRequest, Role, WalletMemberRole, Editor, Owner, Viewer

### Community 86 - "Module Cluster 86"
Cohesion: 0.25
Nodes (8): Circle Plus Icon, Create or Add Action, Delete Action, Trash Bin Icon, Edit Action, Pencil Over Baseline Icon, Note-Taking Application Branding, SharedNote Sticky Notes and Pencil Logo

### Community 87 - "Module Cluster 87"
Cohesion: 0.25
Nodes (7): compilerOptions, allowSyntheticDefaultImports, composite, module, moduleResolution, skipLibCheck, include

### Community 88 - "Module Cluster 88"
Cohesion: 0.25
Nodes (7): TrashNoteResponse, Color, CreatedAt, DeletedAt, Id, Title, UpdatedAt

### Community 89 - "Module Cluster 89"
Cohesion: 0.25
Nodes (7): CreateTodoRequest, Description, DueDate, Position, Priority, Title, CreateTodoRequestValidator

### Community 92 - "Module Cluster 92"
Cohesion: 0.29
Nodes (3): SharedNote.Application.Validators.Wallets, AddWalletMemberRequestValidator, CreateWalletRequestValidator

### Community 93 - "Module Cluster 93"
Cohesion: 0.29
Nodes (6): PagedResult, Items, Page, PageSize, TotalItems, TotalPages

### Community 94 - "Module Cluster 94"
Cohesion: 0.29
Nodes (6): UpdateTodoRequest, Description, DueDate, Position, Priority, Title

### Community 95 - "Module Cluster 95"
Cohesion: 0.29
Nodes (6): WalletTransactionPagedResponse, Items, Page, PageSize, TotalItems, TotalPages

### Community 96 - "Module Cluster 96"
Cohesion: 0.29
Nodes (5): TodoPriority, High, Low, Medium, Urgent

### Community 97 - "Module Cluster 97"
Cohesion: 0.33
Nodes (5): UpdateWalletTransactionRequest, Amount, Description, TransactionDate, Type

### Community 99 - "Module Cluster 99"
Cohesion: 0.70
Nodes (3): localDateKey(), todoDateKey(), TodosPage()

### Community 101 - "Module Cluster 101"
Cohesion: 0.50
Nodes (4): Curved Right Arrow Icon, Navigation or Link Redirect, User Collaboration and Sharing, User Silhouette with Share Nodes Icon

### Community 102 - "Module Cluster 102"
Cohesion: 0.50
Nodes (3): AddWalletMemberRequest, Role, UsernameOrEmail

## Ambiguous Edges - Review These
- `Note GIF Icon (Opaque Black Frame)` → `Note Animated Asset`  [AMBIGUOUS]
  frontend/public/assets/icons/Note.gif · relation: conceptually_related_to

## Knowledge Gaps
- **575 isolated node(s):** `IsAuthenticated`, `UserId`, `net9.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.AspNetCore.OpenApi (9.0.11)` (+570 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 826 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **15 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `User` connect `User Domain Entity` to `Wallet Access & Transfers`, `Notes Lifecycle & Conflicts`, `Note RBAC Access Control`, `Note Domain Entity`, `EF Fluent Configurations`, `Module Cluster 25`, `Module Cluster 28`, `Module Cluster 30`, `Module Cluster 33`, `Module Cluster 43`, `Module Cluster 45`, `Module Cluster 46`, `Module Cluster 48`, `Module Cluster 56`, `Module Cluster 57`, `Module Cluster 59`, `Module Cluster 61`, `Module Cluster 62`, `Module Cluster 63`, `Module Cluster 79`, `Module Cluster 80`?**
  _High betweenness centrality (0.055) - this node is a cross-community bridge._
- **What connects `IsAuthenticated`, `UserId`, `net9.0` to the rest of the system?**
  _575 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Wallet Access & Transfers` be split into smaller, more focused modules?**
  _Cohesion score 0.08354646206308611 - nodes in this community are weakly interconnected._
- **Why does `AppDbContext` connect `Module Cluster 33` to `Wallet Access & Transfers`, `Wallet Statistics & Models`, `Notes Lifecycle & Conflicts`, `Wallet Audit Log Queries`, `Note RBAC Access Control`, `Background Worker & Errors`, `Repositories & EF Core Layer`, `Note Domain Entity`, `User Domain Entity`, `Module Cluster 21`, `Module Cluster 24`, `Module Cluster 25`, `Module Cluster 26`, `Module Cluster 28`, `Module Cluster 30`, `Module Cluster 32`, `Module Cluster 41`, `Module Cluster 43`, `Module Cluster 45`, `Module Cluster 46`, `Module Cluster 48`, `Module Cluster 54`, `Module Cluster 57`, `Module Cluster 59`, `Module Cluster 61`, `Module Cluster 63`, `Module Cluster 69`, `Module Cluster 85`, `Module Cluster 100`?**
  _High betweenness centrality (0.027) - this node is a cross-community bridge._
- **Should `Wallet Statistics & Models` be split into smaller, more focused modules?**
  _Cohesion score 0.05263157894736842 - nodes in this community are weakly interconnected._
- **Why does `SharedNote.Domain.Entities` connect `Repositories & EF Core Layer` to `Module Cluster 33`, `Wallet Audit Log Queries`, `Application Services Core`, `Module Cluster 43`, `JWT & Security Infrastructure`, `Module Cluster 46`, `Module Cluster 45`, `Note Domain Entity`, `Module Cluster 48`, `EF Fluent Configurations`, `User Domain Entity`, `Module Cluster 20`, `Module Cluster 54`, `Module Cluster 25`, `Module Cluster 59`, `Module Cluster 28`, `Module Cluster 57`?**
  _High betweenness centrality (0.023) - this node is a cross-community bridge._

### Low-confidence Hints
_AMBIGUOUS edges — the extractor was unsure. Verify before acting on these._

- **What is the exact relationship between `Note GIF Icon (Opaque Black Frame)` and `Note Animated Asset`?**
  _Edge tagged AMBIGUOUS (relation: conceptually_related_to) - confidence is low._