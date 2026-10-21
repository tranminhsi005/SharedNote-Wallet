import type { ReactNode } from "react";
import { LoaderCircle, RefreshCcw } from "lucide-react";

export const AssetIcon = ({
  name,
  size = 18,
  className = "",
}: {
  name: string;
  size?: number;
  className?: string;
}) => (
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
  ...p
}: {
  children: ReactNode;
  variant?: "primary" | "secondary" | "ghost" | "danger";
} & React.ButtonHTMLAttributes<HTMLButtonElement>) => (
  <button className={`btn btn-${variant}`} {...p}>
    {children}
  </button>
);
export const Card = ({
  children,
  className = "",
  ...p
}: {
  children: ReactNode;
  className?: string;
} & React.HTMLAttributes<HTMLDivElement>) => (
  <div className={`card ${className}`} {...p}>
    {children}
  </div>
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
  title: string;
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
