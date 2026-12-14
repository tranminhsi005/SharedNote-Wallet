import { useEffect, useState } from "react";
import { AnimatePresence, motion } from "framer-motion";
import {
  Navigate,
  Outlet,
  Route,
  Routes,
  useLocation,
  useNavigate,
  useOutlet,
  Link,
} from "react-router-dom";
import {
  Bell,
  ChevronLeft,
  ChevronRight,
  FileText,
  LayoutDashboard,
  LogOut,
  Menu,
  ListTodo,
  Search,
  WalletCards,
  X,
} from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../lib/apiClient";
import { authStorage } from "../lib/authStorage";
import { initials } from "../lib/format";
import type { User } from "../lib/types";
import { AssetIcon } from "../components/ui";
import { LoginPage, RegisterPage } from "../features/auth/pages";
import { DashboardAllWalletsPage as DashboardPage } from "../features/dashboard/DashboardAllWalletsPage";
import { NotesPage, NoteDetailPage, TrashPage } from "../features/notes/pages";
import { WalletsPage, WalletDetailPage } from "../features/wallets/pages";
import { WalletSettingsPage } from "../features/wallets/WalletSettingsPage";
import { ProfilePage } from "../features/profile/ProfilePage";
import { NotificationsPage } from "../features/notifications/NotificationsPage";
import { TodosPage } from "../features/todos/TodosPage";
import { VoiceAgentWidget } from "../features/ai-agent/VoiceAgentWidget";

const nav = [
  { to: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { to: "/notes", label: "Ghi chú", icon: FileText },
  { to: "/todos", label: "Công việc", icon: ListTodo },
  { to: "/wallets", label: "Ví cá nhân", icon: WalletCards },
  { to: "/notifications", label: "Thông báo", icon: Bell },
];
function AuthGuard() {
  return authStorage.get() ? <Outlet /> : <Navigate to="/login" replace />;
}
function PageMotion() {
  const location = useLocation();
  const outlet = useOutlet();
  return (
    <AnimatePresence mode="wait" initial={false}>
      <motion.div
        key={`${location.pathname}${location.search}`}
        className="page-motion-shell"
        initial={{ opacity: 0, y: 28 }}
        animate={{ opacity: 1, y: 0 }}
        exit={{ opacity: 0, y: -18 }}
        transition={{ duration: 0.34, ease: [0.16, 1, 0.3, 1] }}
      >
        {outlet}
      </motion.div>
    </AnimatePresence>
  );
}
function Shell() {
  const [collapsed, setCollapsed] = useState(false);
  const [mobile, setMobile] = useState(false);
  const [compactBottomNav, setCompactBottomNav] = useState(false);
  const loc = useLocation();
  const navg = useNavigate();
  const queryClient = useQueryClient();
  const [globalSearch, setGlobalSearch] = useState("");
  const [searchOpen, setSearchOpen] = useState(false);
  const { data: searchResults } = useQuery<any>({
    queryKey: ["global-search", globalSearch],
    queryFn: async () => (await api.get("/search", { params: { q: globalSearch } })).data,
    enabled: globalSearch.trim().length >= 2,
    staleTime: 300,
  });
  const { data: user } = useQuery({
    queryKey: ["me"],
    queryFn: async () => (await api.get<{ data: User }>("/users/me")).data.data,
    enabled: !!authStorage.get(),
    retry: false,
  });
  const { data: unreadNotifications = 0 } = useQuery({
    queryKey: ["notifications", "unread-count"],
    queryFn: async () => {
      const response = await api.get<any>("/notifications");
      const items = response.data?.data ?? response.data ?? [];
      return Array.isArray(items) ? items.filter((item: any) => !item.isRead).length : 0;
    },
    enabled: !!authStorage.get(),
    refetchInterval: 15000,
    retry: false,
  });
  const logout = async () => {
    try {
      await api.post("/auth/logout", {
        refreshToken: authStorage.get()?.refreshToken,
      });
    } catch {}
    authStorage.clear();
    queryClient.clear();
    navg("/login");
  };
  useEffect(() => setMobile(false), [loc.pathname]);
  useEffect(() => {
    const onScroll = () => setCompactBottomNav(window.scrollY > 28);
    onScroll();
    window.addEventListener("scroll", onScroll, { passive: true });
    return () => window.removeEventListener("scroll", onScroll);
  }, []);
  return (
    <div className="app">
      <button
        className="icon-btn mobile-toggle"
        onClick={() => setMobile(true)}
        aria-label="Mở menu"
      >
        <Menu size={20} />
      </button>
      {mobile && <div className="overlay" onClick={() => setMobile(false)} />}
      <aside
        className={`sidebar ${collapsed ? "collapsed" : ""} ${mobile ? "mobile-open" : ""} ${compactBottomNav ? "bottom-nav-compact" : ""}`}
      >
        <Link className="sidebar-brand" to="/dashboard">
          <span className="brand-mark">S</span>
          <span className="brand-copy">
            <strong>SharedNote</strong>
            <small className="muted">Workspace</small>
          </span>
          <button
            className="icon-btn"
            onClick={(e) => {
              e.preventDefault();
              setCollapsed(!collapsed);
            }}
            aria-label="Thu gọn sidebar"
          >
            {collapsed ? <ChevronRight size={18} /> : <ChevronLeft size={18} />}
          </button>
        </Link>
        <nav className="nav">
          {nav.map(({ to, label, icon: Icon }) => (
            <Link
              key={to}
              className={`nav-link ${loc.pathname.startsWith(to) && !(to === "/notes" && loc.pathname === "/notes/trash") ? "active" : ""}`}
              to={to}
            >
              {loc.pathname.startsWith(to) && !(to === "/notes" && loc.pathname === "/notes/trash") && (
                <motion.span
                  layoutId="nav-active-pill"
                  className="nav-active-pill"
                  initial={{ scaleX: 0.96, scaleY: 1 }}
                  animate={{ scaleX: [0.96, 1.08, 0.97, 1], scaleY: 1 }}
                  transition={{
                    layout: { type: "spring", stiffness: 235, damping: 22, mass: 0.82 },
                    default: { duration: 0.72, times: [0, 0.48, 0.7, 1], ease: [0.22, 0.8, 0.32, 1] },
                  }}
                />
              )}
              <Icon size={19} />
              <span className="nav-label">{label}</span>
              {to === "/notifications" && unreadNotifications > 0 && <span className="nav-notification-badge">{unreadNotifications > 99 ? "99+" : unreadNotifications}</span>}
            </Link>
          ))}
          <Link
            className={`nav-link ${loc.pathname === "/profile" ? "active" : ""}`}
            to="/profile"
          >
            {loc.pathname === "/profile" && (
              <motion.span
                layoutId="nav-active-pill"
                className="nav-active-pill"
                initial={{ scaleX: 0.96, scaleY: 1 }}
                animate={{ scaleX: [0.96, 1.08, 0.97, 1], scaleY: 1 }}
                transition={{
                  layout: { type: "spring", stiffness: 235, damping: 22, mass: 0.82 },
                  default: { duration: 0.72, times: [0, 0.48, 0.7, 1], ease: [0.22, 0.8, 0.32, 1] },
                }}
              />
            )}
            <span className="nav-avatar">
              {initials(user?.fullName || user?.username || "U")}
            </span>
            <span className="nav-label">Hồ sơ</span>
          </Link>
          <Link
            className={`nav-link ${loc.pathname === "/notes/trash" ? "active" : ""}`}
            to="/notes/trash"
          >
            {loc.pathname === "/notes/trash" && (
              <motion.span
                layoutId="nav-active-pill"
                className="nav-active-pill"
                initial={{ scaleX: 0.96, scaleY: 1 }}
                animate={{ scaleX: [0.96, 1.08, 0.97, 1], scaleY: 1 }}
                transition={{
                  layout: { type: "spring", stiffness: 235, damping: 22, mass: 0.82 },
                  default: { duration: 0.72, times: [0, 0.48, 0.7, 1], ease: [0.22, 0.8, 0.32, 1] },
                }}
              />
            )}
            <AssetIcon name="delete.png" size={17} />
            <span className="nav-label">Thùng rác</span>
          </Link>
        </nav>
      </aside>
      <button
        className="logout-float-btn"
        onClick={logout}
        aria-label="Đăng xuất"
        title="Đăng xuất"
      >
        <LogOut size={18} />
      </button>
      <main className={`main ${collapsed ? "expanded" : ""}`}>
        <div className={`global-search ${searchOpen ? "open" : ""}`}>
          <button className="global-search-mobile icon-btn" onClick={() => setSearchOpen(true)} aria-label="Tìm kiếm"><Search size={18} /></button>
          <div className="global-search-input-wrap">
            <Search size={16} />
            <input value={globalSearch} onFocus={() => setSearchOpen(true)} onChange={e => setGlobalSearch(e.target.value)} placeholder="Tìm công việc, giao dịch, ví, thông báo..." />
            {searchOpen && globalSearch && <button className="icon-btn" onClick={() => { setGlobalSearch(""); setSearchOpen(false); }}><X size={15} /></button>}
          </div>
          {searchOpen && globalSearch.trim().length >= 2 && searchResults && <div className="global-search-results">
            {(searchResults.notes ?? []).map((x: any) => <Link key={`n-${x.id}`} to={`/notes/${x.id}`} onClick={() => setSearchOpen(false)}>Ghi chú · {x.title}</Link>)}
            {(searchResults.todos ?? []).map((x: any) => <Link key={`t-${x.id}`} to={`/notes/${x.noteId}`} onClick={() => setSearchOpen(false)}>Công việc · {x.title}</Link>)}
            {(searchResults.wallets ?? []).map((x: any) => <Link key={`w-${x.id}`} to={`/wallets/${x.id}`} onClick={() => setSearchOpen(false)}>Ví · {x.name}</Link>)}
            {(searchResults.transactions ?? []).map((x: any) => <Link key={`tx-${x.id}`} to={`/wallets/${x.walletId}`} onClick={() => setSearchOpen(false)}>Giao dịch · {x.description || "Không có nội dung"}</Link>)}
            {(searchResults.notifications ?? []).map((x: any) => <Link key={`a-${x.id}`} to="/notifications" onClick={() => setSearchOpen(false)}>Thông báo · {x.title}</Link>)}
          </div>}
        </div>
        <Outlet />
      </main>
      <VoiceAgentWidget currentUserKey={user?.id} />
    </div>
  );
}
export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route element={<AuthGuard />}>
        <Route element={<Shell />}>
          <Route index element={<Navigate to="/dashboard" replace />} />
          <Route element={<PageMotion />}>
            <Route path="dashboard" element={<DashboardPage />} />
            <Route path="notes" element={<NotesPage />} />
            <Route path="notes/:noteId" element={<NoteDetailPage />} />
            <Route path="todos" element={<TodosPage />} />
            <Route path="notes/trash" element={<TrashPage />} />
            <Route path="wallets" element={<WalletsPage />} />
            <Route path="wallets/:walletId" element={<WalletDetailPage />} />
            <Route path="wallets/:walletId/settings" element={<WalletSettingsPage />} />
            <Route path="notifications" element={<NotificationsPage />} />
            <Route path="profile" element={<ProfilePage />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
