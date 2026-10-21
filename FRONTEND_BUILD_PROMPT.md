# Prompt xây dựng frontend SharedNote

Bạn là senior frontend engineer. Hãy xây dựng frontend production-ready cho backend SharedNote hiện có trong repository này. Trước khi code, hãy đọc `BACKEND_MEMORY.md`, source backend và `Untitled-1.html`. Backend ASP.NET Core 9 là source of truth cho API, DTO, enum, auth, permission và response shape.

## Mục tiêu

Tạo một SPA có cấu trúc module rõ ràng, chuyển trang mượt, animation macro có chủ đích và giao diện mang cùng tinh thần với `Untitled-1.html`. Không cần sao chép 100% tên file, nhưng phải giữ được hierarchy và trải nghiệm:

- app shell toàn màn hình;
- sidebar cố định bên trái, có thể mở rộng/thu gọn;
- navigation theo route/page thực tế;
- main content thay đổi theo page;
- các section được chia thành header, stats, card, list, form và detail view;
- dashboard là điểm vào chính;
- dữ liệu thật lấy từ SharedNote API, không dùng mock data sau khi tích hợp xong.

Nếu frontend stack chưa được tạo, dùng React + TypeScript + Vite. Dùng React Router cho routing, TanStack Query cho server state/cache, Axios hoặc fetch wrapper cho API, và Tailwind CSS hoặc CSS Modules theo convention nhất quán. Dùng lucide-react hoặc icon library tương đương; không viết SVG icon dài thủ công nếu không cần thiết.

## Visual direction bắt buộc

Giữ visual language từ `Untitled-1.html`:

- nền chính: `#000000`;
- card/surface: `#111111`;
- border: `#222222`;
- text phụ/muted: `#7e7e7e`;
- accent chính: `#C6FF3D`;
- text chính: `#FFFFFF`;
- nguy hiểm/expense/quá hạn: nhóm đỏ tương phản, ưu tiên `#f87171`;
- input nền đen hoặc transparent, placeholder gần `#555555`;
- selection: nền lime, chữ đen;
- font chính: `Plus Jakarta Sans`, weight 400/500/600/700/800;
- heading lớn, đậm, tracking hơi tight;
- card bo góc lớn khoảng 16–24px;
- border mảnh, nhiều khoảng thở, layout tối giản;
- không dùng gradient sặc sỡ, glassmorphism nặng, shadow lớn hoặc màu nền sáng làm thay đổi tinh thần thiết kế.

Tạo design tokens tập trung trong một nơi, ví dụ `src/styles/tokens.css` hoặc `tailwind.config`, để không rải magic color trong component. Dùng CSS variables cho màu, radius, easing và duration.

## Animation và chuyển trang

Animation là một phần quan trọng của sản phẩm, nhưng phải nhanh, có hierarchy và không gây mệt:

1. Khi route/page thay đổi, animate page wrapper bằng fade + translateY khoảng 24–50px, duration khoảng 500–800ms, easing mềm.
2. Header page xuất hiện trước, sau đó các `.stagger-item` xuất hiện lần lượt với stagger khoảng 60–100ms.
3. Card/list item dùng fade + translateX nhẹ hoặc scale từ 0.98 lên 1; không làm layout nhảy.
4. Sidebar mở/thu gọn bằng width/padding/opacity transition khoảng 400–500ms với easing cubic-bezier mềm.
5. Button có press/ripple nhẹ, hover nâng lên khoảng 2px và đổi border; không lạm dụng transform.
6. Tab/switch active dùng transition rõ ràng giữa nền trắng/lime và chữ đen.
7. Modal, drawer, toast, dropdown và form feedback đều có enter/exit animation.
8. Tôn trọng `prefers-reduced-motion`: giảm hoặc tắt animation khi người dùng yêu cầu.
9. Chọn một animation engine nhất quán. Có thể dùng GSAP cho macro page transitions/stagger, kết hợp CSS transition hoặc Framer Motion cho component transition; không trộn nhiều cách không kiểm soát.
10. Không animate mọi text hoặc mọi render. Animation phải phục vụ định hướng người dùng.

## Custom cursor — không được triển khai

Tuyệt đối không copy phần custom cursor trong `Untitled-1.html`:

- không tạo `#cursor-dot`;
- không tạo `#cursor-magnifier`;
- không dùng `cursor: none`;
- không đăng ký `mousemove`, `mouseenter`, `mouseleave` để điều khiển cursor;
- không thêm cursor follower, magnifier, blend-mode cursor hoặc con trỏ giả dưới bất kỳ tên nào;
- giữ cursor mặc định của hệ điều hành/trình duyệt;
- hover/focus vẫn cần đẹp bằng border, color, shadow và transform thông thường.

## Cấu trúc thư mục đề xuất

Có thể đổi tên cho phù hợp, nhưng phải giữ separation tương đương:

```text
src/
  app/
    App.tsx
    router.tsx
    providers.tsx
    queryClient.ts
  assets/
  components/
    layout/
      AppShell.tsx
      Sidebar.tsx
      SidebarNav.tsx
      PageTransition.tsx
      MobileNavigation.tsx
    ui/
      Button.tsx
      Card.tsx
      Input.tsx
      Select.tsx
      Modal.tsx
      Drawer.tsx
      EmptyState.tsx
      LoadingState.tsx
      ErrorState.tsx
      Pagination.tsx
      StatusBadge.tsx
      AnimatedList.tsx
  features/
    auth/
      api.ts
      types.ts
      hooks.ts
      pages/
        LoginPage.tsx
        RegisterPage.tsx
    dashboard/
      api.ts
      hooks.ts
      components/
        StatCard.tsx
        PriorityTasksCard.tsx
        RecentTransactionsCard.tsx
      pages/DashboardPage.tsx
    notes/
      api.ts
      types.ts
      hooks.ts
      components/
        NoteCard.tsx
        NoteEditor.tsx
        NoteFilters.tsx
        NotePermissionBadge.tsx
      pages/
        NotesPage.tsx
        NoteDetailPage.tsx
        TrashPage.tsx
    todos/
    comments/
    sharing/
    notifications/
    profile/
    wallets/
      api.ts
      types.ts
      hooks.ts
      components/
        WalletCard.tsx
        WalletStats.tsx
        TransactionTable.tsx
        TransactionForm.tsx
        WalletCategoryManager.tsx
        WalletMemberManager.tsx
        AuditLogTable.tsx
      pages/
        WalletsPage.tsx
        WalletDetailPage.tsx
        WalletTransactionsPage.tsx
        WalletSettingsPage.tsx
  lib/
    apiClient.ts
    authStorage.ts
    date.ts
    currency.ts
    errors.ts
    permissions.ts
  hooks/
  types/
  styles/
    globals.css
    tokens.css
    animations.css
  main.tsx
```

Mỗi feature tự sở hữu API functions, types, hooks, components và pages của nó. Component dùng chung chỉ chứa UI behavior tổng quát; không đưa logic nghiệp vụ wallet/note vào `components/ui`.

## App shell và page map

Dùng sidebar desktop tương tự `Untitled-1.html`, responsive thành drawer/bottom navigation trên màn hình nhỏ. Navigation nên có:

- Dashboard;
- Notes;
- Todos;
- Wallets;
- Notifications;
- Profile;
- Trash nếu user có quyền/trang phù hợp.

Route đề xuất:

```text
/login
/register
/
/dashboard
/notes
/notes/:noteId
/notes/trash
/wallets
/wallets/:walletId
/wallets/:walletId/transactions
/wallets/:walletId/settings
/notifications
/profile
```

Redirect unauthenticated users về `/login`; sau login quay lại route trước đó nếu có. Route guard không thay thế backend authorization: luôn xử lý 401/403 từ API.

## Kết nối backend

Implement API client tập trung:

- base URL lấy từ environment, ví dụ `VITE_API_BASE_URL`;
- tự động attach `Authorization: Bearer <accessToken>`;
- khi access token hết hạn, chỉ cho phép một refresh request đang chạy, queue các request còn lại, retry sau khi refresh thành công;
- refresh thất bại thì clear auth state và điều hướng về login;
- chuẩn hóa `ApiResponse<T>`, paged response và RFC 7807 ProblemDetails;
- hiển thị validation errors theo field khi `422`;
- toast/banner cho lỗi tổng quát;
- không log token, password hoặc dữ liệu nhạy cảm.

Tạo typed API theo backend trong `BACKEND_MEMORY.md`, bao gồm auth, users, notes, todos, comments, sharing, notifications, wallets, members, categories, transactions, transfers, statistics và audit logs. Không tự bịa endpoint. Nếu response shape chưa chắc chắn, kiểm tra controller/DTO/Swagger trước khi viết adapter.

## Data và interaction requirements

- Dùng TanStack Query hoặc cơ chế tương đương để cache/invalidate server state.
- Các thao tác create/update/delete/complete/read dùng mutation có loading, success, error và invalidation rõ ràng.
- Dashboard lấy statistics thật từ API; không tự tính balance bằng dữ liệu mock.
- Wallet amount dùng decimal-safe handling và format theo currency của wallet.
- Notes hỗ trợ archive, pin, restore, permanent delete và trash.
- Note sharing phải hiển thị permission Viewer/Commenter/Editor và disable action không được phép.
- Wallet member role là Owner/Editor/Viewer; disable action dựa trên role nhưng vẫn xử lý 403.
- Danh sách phân trang phải giữ filter/sort trong URL khi hợp lý.
- Có loading skeleton, empty state, error state và retry.
- Có confirmation cho permanent delete, revoke share, remove member và transaction delete/reversal.
- Forms dùng schema validation nhất quán và map lỗi server về đúng input.

## Responsive/accessibility

- Desktop ưu tiên sidebar cố định; tablet/mobile dùng drawer hoặc bottom nav.
- Không để bảng wallet tràn màn hình; mobile có card/list representation.
- Tất cả button/input/dialog có keyboard focus rõ ràng.
- Dùng semantic HTML, label thật, aria-label cho icon-only buttons.
- Contrast phải đủ đọc trên nền đen.
- Animation phải có reduced-motion fallback.

## Definition of done

1. Frontend chạy được bằng dev command của project và build production thành công.
2. Không còn mock data trong các flow đã nối API.
3. Chuyển route/page có page transition và stagger animation mượt.
4. Sidebar open/close và responsive navigation hoạt động.
5. Auth persistence, refresh token và logout hoạt động.
6. Các trạng thái loading/empty/error/validation/permission đều có UI.
7. Không có bất kỳ custom cursor nào trong CSS, DOM hoặc JavaScript.
8. Visual tokens, font Plus Jakarta Sans, palette black/card/border/muted/lime và card treatment nhất quán với `Untitled-1.html`.
9. Chạy lint/typecheck/test/build nếu project có các scripts tương ứng.
10. Sau khi hoàn thành, báo cáo cấu trúc thư mục, route đã làm, API đã nối, animation system và các endpoint còn cần xác nhận.

Hãy triển khai theo từng vertical slice: trước hết AppShell + auth + dashboard, sau đó notes/todos, rồi wallets, sharing/notifications/profile. Mỗi slice phải chạy được và giữ nguyên design system/animation system chung.
