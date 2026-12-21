import { FormEvent, useEffect, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { AnimatePresence, motion } from "framer-motion";
import { useQueryClient } from "@tanstack/react-query";
import { CheckCircle, Eye, EyeOff, LogIn, UserPlus } from "lucide-react";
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

function PasswordInput({
  value,
  onChange,
  name = "password",
  autoComplete,
  placeholder,
}: {
  value: string;
  onChange: (value: string) => void;
  name?: string;
  autoComplete?: string;
  placeholder?: string;
}) {
  const [visible, setVisible] = useState(false);
  return (
    <div className="password-field">
      <input
        className="input"
        name={name}
        autoComplete={autoComplete}
        type={visible ? "text" : "password"}
        required
        placeholder={placeholder}
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
      <button
        type="button"
        className="password-toggle"
        aria-label={visible ? "Ẩn mật khẩu" : "Hiện mật khẩu"}
        onClick={() => setVisible((current) => !current)}
      >
        {visible ? <EyeOff size={17} /> : <Eye size={17} />}
      </button>
    </div>
  );
}

function OtpVerifyRow({
  value,
  onChange,
  onVerify,
  disabled,
  placeholder,
  required,
}: {
  value: string;
  onChange: (value: string) => void;
  onVerify: () => void;
  disabled: boolean;
  placeholder: string;
  required?: boolean;
}) {
  return (
    <div className="otp-email-row">
      <input
        className="input"
        inputMode="numeric"
        maxLength={6}
        required={required}
        placeholder={placeholder}
        value={value}
        onChange={(e) => onChange(e.target.value)}
      />
      <Button type="button" disabled={disabled} onClick={onVerify}>
        Xác nhận
      </Button>
    </div>
  );
}

/* ─── Login form ─────────────────────────────────────────── */
function LoginForm({
  onSwitch,
  onForgot,
  initialUsername = "",
  successNotice = "",
}: {
  onSwitch: () => void;
  onForgot: () => void;
  initialUsername?: string;
  successNotice?: string;
}) {
  const [form, setForm] = useState({
    usernameOrEmail: initialUsername,
    password: "",
  });
  const [error, setError] = useState("");
  const [success, setSuccess] = useState(successNotice);
  const [busy, setBusy] = useState(false);
  const nav = useNavigate();
  const loc = useLocation();
  const queryClient = useQueryClient();

  useEffect(() => {
    if (initialUsername) {
      setForm((prev) => ({ ...prev, usernameOrEmail: initialUsername }));
    }
  }, [initialUsername]);

  useEffect(() => {
    if (successNotice) {
      setSuccess(successNotice);
    }
  }, [successNotice]);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError("");
    setSuccess("");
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
      {success && (
        <div className="success-message">
          <CheckCircle size={16} style={{ flexShrink: 0 }} />
          <span>{success}</span>
        </div>
      )}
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
        <PasswordInput value={form.password} autoComplete="current-password" placeholder="••••••••" onChange={(password) => setForm({ ...form, password })} />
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
      <button type="button" className="auth-switch-link" onClick={onForgot} style={{ justifySelf: "center" }}>Quên mật khẩu?</button>
    </form>
  );
}

function ForgotPasswordForm({ onBack, onSuccess }: { onBack: () => void; onSuccess: (email: string) => void }) {
  const [email, setEmail] = useState("");
  const [otp, setOtp] = useState("");
  const [sent, setSent] = useState(false);
  const [verified, setVerified] = useState(false);
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const send = async () => {
    setBusy(true);
    setError("");
    try {
      await api.post("/auth/forgot-password/send", { email: email.trim() });
      setSent(true);
    } catch (e: any) {
      setError(e.response?.data?.message || "Không thể gửi OTP.");
    } finally {
      setBusy(false);
    }
  };

  const verify = async () => {
    setBusy(true);
    setError("");
    try {
      await api.post("/auth/email-verification/verify", { email: email.trim(), code: otp });
      setVerified(true);
    } catch (e: any) {
      setError(e.response?.data?.message || "OTP không đúng hoặc đã hết hạn.");
    } finally {
      setBusy(false);
    }
  };

  const reset = async (event: FormEvent) => {
    event.preventDefault();
    if (password !== confirm) {
      setError("Mật khẩu xác nhận không khớp.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      await api.post("/auth/forgot-password/reset", { email: email.trim(), code: otp, newPassword: password });
      onSuccess(email.trim());
    } catch (e: any) {
      setError(e.response?.data?.message || "Không thể cập nhật mật khẩu.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <form className="auth-form form-grid" onSubmit={reset}>
      <label>
        <span className="label">Gmail</span>
        <div className="otp-email-row">
          <input
            className="input"
            type="email"
            required
            value={email}
            disabled={verified}
            placeholder="you@example.com"
            onChange={(e) => {
              setEmail(e.target.value);
              setSent(false);
              setVerified(false);
            }}
          />
          <Button type="button" variant="secondary" disabled={busy || sent || !email.trim()} onClick={() => void send()}>
            {sent ? "Đã gửi" : busy ? "..." : "Gửi OTP"}
          </Button>
        </div>
      </label>
      {sent && !verified && (
        <OtpVerifyRow
          value={otp}
          onChange={setOtp}
          onVerify={() => void verify()}
          disabled={busy || otp.length !== 6}
          placeholder="Nhập OTP"
          required
        />
      )}
      {verified && (
        <>
          <label>
            <span className="label">Mật khẩu mới</span>
            <PasswordInput value={password} autoComplete="new-password" placeholder="Tối thiểu 8 ký tự" onChange={setPassword} />
          </label>
          <label>
            <span className="label">Xác nhận mật khẩu mới</span>
            <PasswordInput value={confirm} autoComplete="new-password" placeholder="Nhập lại mật khẩu mới" onChange={setConfirm} />
          </label>
          <Button disabled={busy}>{busy ? "Đang cập nhật..." : "Cập nhật mật khẩu"}</Button>
        </>
      )}
      {error && <div className="error">{error}</div>}
      <button type="button" className="auth-switch-link" onClick={onBack}>Quay lại đăng nhập</button>
    </form>
  );
}

/* ─── Register form ──────────────────────────────────────── */
function RegisterForm({
  onSwitch,
  onSuccess,
}: {
  onSwitch: () => void;
  onSuccess?: (username: string) => void;
}) {
  const [form, setForm] = useState({ username: "", email: "", password: "" });
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [busy, setBusy] = useState(false);
  const [otp, setOtp] = useState("");
  const [otpSent, setOtpSent] = useState(false);
  const [emailVerified, setEmailVerified] = useState(false);
  const [otpBusy, setOtpBusy] = useState(false);
  const sendOtp = async () => {
    if (!form.email.trim()) return;
    setOtpBusy(true);
    setError("");
    try {
      await api.post("/auth/email-verification/send", { email: form.email.trim() }, { timeout: 15000 });
      setOtpSent(true);
    } catch (e: any) {
      setError(
        e.response?.data?.message ||
          (e.code === "ECONNABORTED" ? "Gửi OTP quá lâu, vui lòng thử lại." : "Không thể gửi OTP đến email này."),
      );
    } finally {
      setOtpBusy(false);
    }
  };

  const verifyOtp = async () => {
    setOtpBusy(true);
    setError("");
    try {
      await api.post("/auth/email-verification/verify", { email: form.email.trim(), code: otp });
      setEmailVerified(true);
    } catch (e: any) {
      setError(e.response?.data?.message || "OTP không đúng hoặc đã hết hạn.");
    } finally {
      setOtpBusy(false);
    }
  };

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    if (!emailVerified) { setError("Vui lòng xác thực email bằng OTP trước khi đăng ký."); return; }
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await api.post("/auth/register", form);
      const registeredUser = form.username;
      setSuccess("Đăng ký tài khoản thành công! Đang chuyển sang đăng nhập...");
      setTimeout(() => {
        if (onSuccess) {
          onSuccess(registeredUser);
        } else {
          onSwitch();
        }
      }, 1200);
    } catch (e: any) {
      setError(e.response?.data?.detail || "Đăng ký thất bại.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <form className="auth-form form-grid" onSubmit={submit}>
      {success && (
        <div className="success-message">
          <CheckCircle size={16} style={{ flexShrink: 0 }} />
          <span>{success}</span>
        </div>
      )}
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
        <div className="otp-email-row">
          <input
            className="input"
            type="email"
            required
            placeholder="you@example.com"
            value={form.email}
            disabled={emailVerified}
            onChange={(e) => {
              setForm({ ...form, email: e.target.value });
              setEmailVerified(false);
            }}
          />
          <Button
            type="button"
            variant="secondary"
            disabled={otpBusy || emailVerified || !form.email.trim()}
            onClick={() => void sendOtp()}
          >
            {otpBusy ? "..." : emailVerified ? "Đã xác thực" : "Gửi OTP"}
          </Button>
        </div>
      </label>
      {otpSent && !emailVerified && (
        <OtpVerifyRow
          value={otp}
          onChange={setOtp}
          onVerify={() => void verifyOtp()}
          disabled={otpBusy || otp.length !== 6}
          placeholder="Nhập mã OTP"
        />
      )}
      <label>
        <span className="label">Mật khẩu</span>
        <PasswordInput value={form.password} autoComplete="new-password" placeholder="Tối thiểu 8 ký tự" onChange={(password) => setForm({ ...form, password })} />
      </label>
      {error && <div className="error">{error}</div>}
      <Button disabled={busy || !!success} style={{ marginTop: 4 }}>
        {busy ? "Đang tạo..." : success ? "Đã đăng ký thành công" : "Tạo tài khoản"}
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
  const [registeredUsername, setRegisteredUsername] = useState("");
  const [successNotice, setSuccessNotice] = useState("");
  const [forgot, setForgot] = useState(false);

  const handleSwitch = (next: "login" | "register") => {
    setDir(next === "register" ? 1 : -1);
    setTab(next);
  };

  const handleRegisterSuccess = (username: string) => {
    setRegisteredUsername(username);
    setSuccessNotice("Đăng ký tài khoản thành công! Vui lòng đăng nhập để bắt đầu.");
    handleSwitch("login");
  };

  const handleResetSuccess = (email: string) => {
    setRegisteredUsername(email);
    setSuccessNotice("Mật khẩu đã được cập nhật. Vui lòng đăng nhập.");
    setForgot(false);
    setTab("login");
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
        {!forgot && <AuthTabs active={tab} onChange={handleSwitch} />}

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
                {forgot ? "Khôi phục tài khoản" : tab === "login" ? "Chào mừng trở lại" : "Bắt đầu miễn phí"}
              </p>
              <h1 className="auth-title">
                {forgot ? "Quên mật khẩu" : tab === "login" ? "Đăng nhập" : "Tạo tài khoản"}
              </h1>
              <p className="muted" style={{ fontSize: 14, marginTop: 6, marginBottom: 24 }}>
                {forgot ? "Nhập email và xác nhận OTP để đặt mật khẩu mới." : tab === "login"
                  ? "Tiếp tục quản lý workspace của bạn."
                  : "Ghi chú, công việc và tài chính — mọi thứ một nơi."}
              </p>
              {forgot ? <ForgotPasswordForm onBack={() => setForgot(false)} onSuccess={handleResetSuccess} /> : tab === "login" ? (
                <LoginForm
                  onSwitch={() => {
                    setSuccessNotice("");
                    handleSwitch("register");
                  }}
                  initialUsername={registeredUsername}
                  successNotice={successNotice}
                  onForgot={() => setForgot(true)}
                />
              ) : (
                <RegisterForm
                  onSwitch={() => {
                    setSuccessNotice("");
                    handleSwitch("login");
                  }}
                  onSuccess={handleRegisterSuccess}
                />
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
