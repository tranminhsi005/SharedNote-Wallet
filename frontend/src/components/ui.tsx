import { useState, type ReactNode } from "react";
import { CircleCheckBig, LoaderCircle, RefreshCcw } from "lucide-react";
import { motion } from "framer-motion";
import type { HTMLMotionProps } from "framer-motion";

export const SlidingNumber = ({
  value,
  className = "",
  ariaLabel,
}: {
  value: string | number;
  className?: string;
  ariaLabel?: string;
}) => {
  const text = String(value);
  return (
    <span className={`sliding-number ${className}`} aria-label={ariaLabel ?? text}>
      <span aria-hidden="true">
        {Array.from(text).map((character, index) => (
          <span className="sliding-number-slot" key={`${text}-${index}-${character}`}>
            <motion.span
              initial={{ y: "110%", opacity: 0 }}
              animate={{ y: 0, opacity: 1 }}
              transition={{ type: "spring", stiffness: 300, damping: 24, mass: 0.65, delay: index * 0.035 }}
            >
              {character}
            </motion.span>
          </span>
        ))}
      </span>
    </span>
  );
};

export const AssetIcon = ({
  name,
  size = 18,
  className = "",
}: {
  name: string;
  size?: number;
  className?: string;
}) => name === "tick.png" ? (
  <CircleCheckBig size={size} strokeWidth={1.8} className={`asset-icon ${className}`} aria-hidden="true" />
) : (
  <img
    src={`/assets/icons/${name}`}
    alt=""
    aria-hidden="true"
    className={`asset-icon ${className}`}
    style={{ width: size, height: size }}
  />
);
export const Button = ({
  children,
  variant = "primary",
  onPointerDown,
  ...p
}: {
  children: ReactNode;
  variant?: "primary" | "secondary" | "ghost" | "danger";
} & HTMLMotionProps<"button">) => {
  const [ripple, setRipple] = useState(0);
  return (
    <motion.button
      className={`btn btn-${variant} ripple-button`}
      whileHover={{ y: -1, scale: 1.015 }}
      whileTap={{ scale: 0.965, y: 1 }}
      transition={{ type: "spring", stiffness: 520, damping: 28, mass: 0.55 }}
      onPointerDown={(event) => {
        setRipple(Date.now());
        onPointerDown?.(event);
      }}
      {...p}
    >
      {ripple > 0 && <span key={ripple} className="ripple-wave" />}
      <span className="button-content">{children}</span>
    </motion.button>
  );
};

export const Select = ({
  children,
  className = "",
  ...props
}: React.SelectHTMLAttributes<HTMLSelectElement>) => (
  <select className={`select animate-select ${className}`} {...props}>{children}</select>
);

export const Pagination = ({
  page,
  totalPages,
  onChange,
}: {
  page: number;
  totalPages: number;
  onChange: (page: number) => void;
}) => totalPages > 1 ? (
  <div className="pagination" aria-label="Phân trang">
    <Button variant="ghost" disabled={page <= 1} onClick={() => onChange(page - 1)}>‹ Trước</Button>
    <span className="pagination-current">Trang {page} / {totalPages}</span>
    <Button variant="ghost" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>Sau ›</Button>
  </div>
) : null;
export const Card = ({
  children,
  className = "",
  ...p
}: {
  children: ReactNode;
  className?: string;
} & HTMLMotionProps<"div">) => (
  <motion.div
    className={`card animate-surface ${className}`}
    initial={{ opacity: 0, y: 10 }}
    animate={{ opacity: 1, y: 0 }}
    transition={{ duration: 0.38, ease: [0.16, 1, 0.3, 1] }}
    {...p}
  >
    {children}
  </motion.div>
);
export const Loading = () => (
  <div className="skeleton-screen" role="status" aria-label="Đang tải dữ liệu">
    <span className="skeleton skeleton-heading" />
    <span className="skeleton skeleton-line" />
    <span className="skeleton skeleton-line short" />
    <div className="skeleton-list">
      <span className="skeleton skeleton-row" />
      <span className="skeleton skeleton-row" />
      <span className="skeleton skeleton-row" />
    </div>
    <span className="loading-caption"><LoaderCircle className="spin" size={15} /> Đang tải dữ liệu...</span>
  </div>
);
export const ErrorBox = ({ onRetry }: { onRetry?: () => void }) => (
  <div className="error">
    Không thể tải dữ liệu.{" "}
    <button className="btn btn-ghost" onClick={onRetry}>
      <RefreshCcw size={14} /> Thử lại
    </button>
  </div>
);
export const Empty = ({
  title = "Chưa có dữ liệu",
  children,
}: {
  title?: string;
  children?: ReactNode;
}) => (
  <div className="empty">
    <p>{title}</p>
    <small>{children}</small>
  </div>
);
export const PageHeader = ({
  eyebrow,
  title,
  action,
}: {
  eyebrow: string;
  title: ReactNode;
  action?: ReactNode;
}) => (
  <header className="page-header">
    <div>
      {eyebrow && <p className="eyebrow">{eyebrow}</p>}
      <h1 className="h1">{title}</h1>
    </div>
    {action}
  </header>
);

export const Modal = ({
  id,
  width,
  maxHeight,
  children,
}: {
  id: string;
  width: string;
  maxHeight?: string;
  children: ReactNode;
}) => (
  <div id={id} className="overlay" style={{ display: "grid", placeItems: "center" }}>
    <Card style={{ width, ...(maxHeight ? { maxHeight, overflowY: "auto" } : {}) }}>
      {children}
    </Card>
  </div>
);
