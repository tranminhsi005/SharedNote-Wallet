import { FormEvent, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { AnimatePresence, motion } from "framer-motion";
import { useQueryClient } from "@tanstack/react-query";
import { LogIn, UserPlus } from "lucide-react";
import { api } from "../../lib/apiClient";
import { authStorage } from "../../lib/authStorage";
import type { ApiResponse, AuthResponse } from "../../lib/types";
import { Button } from "../../components/ui";

/* ─── Shared animated pill tab toggle ───────────────────── */
function AuthTabs({
  active,
  onChange,
}: {
  active: "login" | "register";
  onChange: (v: "login" | "register") => void;
}) {
  const tabs = [
    { key: "login" as const, label: "Đăng nhập", icon: LogIn },
    { key: "register" as const, label: "Đăng ký", icon: UserPlus },
  ];
  return (
    <div className="auth-tabs">
      {tabs.map(({ key, label, icon: Icon }) => (
        <button
          key={key}
          className={`auth-tab-btn ${active === key ? "active" : ""}`}
          onClick={() => onChange(key)}
          type="button"
        >
          {active === key && (
            <motion.span
              layoutId="auth-active-pill"
              className="auth-tab-pill"
              initial={{ scaleX: 0.94, scaleY: 1 }}
              animate={{ scaleX: [0.94, 1.07, 0.97, 1], scaleY: 1 }}
              transition={{
                layout: { type: "spring", stiffness: 235, damping: 22, mass: 0.82 },
                default: { duration: 0.72, times: [0, 0.48, 0.7, 1], ease: [0.22, 0.8, 0.32, 1] },
              }}
            />
          )}
          <span className="auth-tab-label">
            <Icon size={14} />
            {label}
          </span>
        </button>
      ))}
    </div>
  );
}

/* ─── Slide variants ─────────────────────────────────────── */
const slideVariants = {
  enter: (dir: number) => ({
    x: dir > 0 ? 60 : -60,
    opacity: 0,
    scale: 0.97,
  }),
  center: { x: 0, opacity: 1, scale: 1 },
  exit: (dir: number) => ({
    x: dir > 0 ? -60 : 60,
    opacity: 0,
    scale: 0.97,
  }),
};

const slideTransition = {
  type: "spring" as const,
  stiffness: 260,
  damping: 26,
  mass: 0.9,
};

/* ─── Login form ─────────────────────────────────────────── */
function LoginForm({ onSwitch }: { onSwitch: () => void }) {
  const [form, setForm] = useState({ usernameOrEmail: "", password: "" });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const nav = useNavigate();
  const loc = useLocation();
  const queryClient = useQueryClient();

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      const r = await api.post<ApiResponse<AuthResponse>>("/auth/login", form);
      queryClient.clear();
      authStorage.set(r.data.data);
      nav((loc.state as { from?: string })?.from || "/dashboard");
    } catch (e: any) {
      setError(e.response?.data?.detail || "Đăng nhập thất bại.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <form className="auth-form form-grid" onSubmit={submit} autoComplete="on">
      <label>
        <span className="label">Username hoặc email</span>
        <input
          className="input"
          name="username"
          autoComplete="username"
          required
          placeholder="you@example.com"
          value={form.usernameOrEmail}
          onChange={(e) => setForm({ ...form, usernameOrEmail: e.target.value })}
        />
      </label>
      <label>
        <span className="label">Mật khẩu</span>
        <input
          className="input"
          name="password"
          autoComplete="current-password"
          type="password"
          required
          placeholder="••••••••"
          value={form.password}
          onChange={(e) => setForm({ ...form, password: e.target.value })}
        />
      </label>
      {error && <div className="error">{error}</div>}
      <Button disabled={busy} style={{ marginTop: 4 }}>
        {busy ? "Đang đăng nhập..." : "Đăng nhập"}
      </Button>
      <p className="muted" style={{ textAlign: "center", fontSize: 13, margin: 0 }}>
        Chưa có tài khoản?{" "}
        <button type="button" className="auth-switch-link" onClick={onSwitch}>
          Đăng ký ngay
        </button>
      </p>
    </form>
  );
}

/* ─── Register form ──────────────────────────────────────── */
function RegisterForm({ onSwitch }: { onSwitch: () => void }) {
  const [form, setForm] = useState({ username: "", email: "", password: "" });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const nav = useNavigate();

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try {
      await api.post("/auth/register", form);
      nav("/login");
    } catch (e: any) {
      setError(e.response?.data?.detail || "Đăng ký thất bại.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <form className="auth-form form-grid" onSubmit={submit}>
      <label>
        <span className="label">Username</span>
        <input
          className="input"
          required
          placeholder="your_username"
          value={form.username}
          onChange={(e) => setForm({ ...form, username: e.target.value })}
        />
      </label>
      <label>
        <span className="label">Email</span>
        <input
          className="input"
          type="email"
          required
          placeholder="you@example.com"
          value={form.email}
          onChange={(e) => setForm({ ...form, email: e.target.value })}
        />
      </label>
      <label>
        <span className="label">Mật khẩu</span>
        <input
          className="input"
          type="password"
          minLength={8}
          required
          placeholder="Tối thiểu 8 ký tự"
          value={form.password}
          onChange={(e) => setForm({ ...form, password: e.target.value })}
        />
      </label>
      {error && <div className="error">{error}</div>}
      <Button disabled={busy} style={{ marginTop: 4 }}>
        {busy ? "Đang tạo..." : "Tạo tài khoản"}
      </Button>
      <p className="muted" style={{ textAlign: "center", fontSize: 13, margin: 0 }}>
        Đã có tài khoản?{" "}
        <button type="button" className="auth-switch-link" onClick={onSwitch}>
          Đăng nhập
        </button>
      </p>
    </form>
  );
}

/* ─── Unified auth page ──────────────────────────────────── */
function AuthPage({ initial }: { initial: "login" | "register" }) {
  const [tab, setTab] = useState<"login" | "register">(initial);
  const [dir, setDir] = useState(0);

  const handleSwitch = (next: "login" | "register") => {
    setDir(next === "register" ? 1 : -1);
    setTab(next);
  };

  return (
    <main className="auth-page">
      <div className="auth-blob auth-blob-1" />
      <div className="auth-blob auth-blob-2" />

      <motion.div
        layout
        className="auth-card card"
        initial={{ opacity: 0, y: 32, scale: 0.97 }}
        animate={{ opacity: 1, y: 0, scale: 1 }}
        transition={{
          layout: { type: "spring", stiffness: 260, damping: 28, mass: 0.9 },
          opacity: { duration: 0.6, ease: [0.16, 1, 0.3, 1] },
          y: { duration: 0.6, ease: [0.16, 1, 0.3, 1] },
          scale: { duration: 0.6, ease: [0.16, 1, 0.3, 1] },
        }}
      >
        {/* Brand */}
        <div className="auth-brand">
          <Link to="/" className="auth-brand-link">
            <img className="auth-logo-gif" src="/assets/icons/Note.gif" alt="SharedNote" />
            <span>
              <strong>SharedNote</strong>
              <small className="muted" style={{ display: "block", fontSize: 11 }}>
                Workspace cá nhân
              </small>
            </span>
          </Link>
        </div>

        {/* Tab toggle */}
        <AuthTabs active={tab} onChange={handleSwitch} />

        {/* Heading + form */}
        <motion.div layout className="auth-form-wrap">
          <AnimatePresence mode="wait" custom={dir}>
            <motion.div
              key={tab}
              custom={dir}
              variants={slideVariants}
              initial="enter"
              animate="center"
              exit="exit"
              transition={slideTransition}
            >
              <p className="eyebrow" style={{ marginTop: 24, marginBottom: 4 }}>
                {tab === "login" ? "Chào mừng trở lại" : "Bắt đầu miễn phí"}
              </p>
              <h1 className="auth-title">
                {tab === "login" ? "Đăng nhập" : "Tạo tài khoản"}
              </h1>
              <p className="muted" style={{ fontSize: 14, marginTop: 6, marginBottom: 24 }}>
                {tab === "login"
                  ? "Tiếp tục quản lý workspace của bạn."
                  : "Ghi chú, công việc và tài chính — mọi thứ một nơi."}
              </p>
              {tab === "login" ? (
                <LoginForm onSwitch={() => handleSwitch("register")} />
              ) : (
                <RegisterForm onSwitch={() => handleSwitch("login")} />
              )}
            </motion.div>
          </AnimatePresence>
        </motion.div>
      </motion.div>
    </main>
  );
}

export function LoginPage() {
  return <AuthPage initial="login" />;
}

export function RegisterPage() {
  return <AuthPage initial="register" />;
}
