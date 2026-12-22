type TodoProgressBarProps = {
  completed: number;
  total: number;
  compact?: boolean;
  className?: string;
};

export function TodoProgressBar({
  completed,
  total,
  compact = false,
  className = '',
}: TodoProgressBarProps) {
  if (total <= 0) return null;

  const safeCompleted = Math.max(0, Math.min(completed, total));
  const remaining = total - safeCompleted;
  const percent = Math.round((safeCompleted / total) * 100);
  const isComplete = remaining === 0;

  return (
    <div
      className={`todo-progress ${compact ? 'is-compact' : ''} ${className}`.trim()}
      role="progressbar"
      aria-label="Tiến độ công việc"
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={percent}
      aria-valuetext={`${safeCompleted} đã xong, ${remaining} chưa xong (${percent}%)`}
    >
      <div className="todo-progress-meta">
        <span className="todo-progress-counts">
          {compact ? (
            <>
              <span className="todo-progress-done">{safeCompleted} xong</span>
              <span className="todo-progress-sep"> · </span>
              <span className="todo-progress-pending">{remaining} chưa</span>
            </>
          ) : (
            <>
              <span className="todo-progress-done">Đã xong {safeCompleted}</span>
              <span className="todo-progress-sep"> · </span>
              <span className="todo-progress-pending">Chưa xong {remaining}</span>
            </>
          )}
        </span>
        <span className={`todo-progress-pct ${isComplete ? 'is-complete' : ''}`}>{percent}%</span>
      </div>
      <div className="todo-progress-track">
        <div
          className={`todo-progress-fill ${isComplete ? 'is-complete' : ''}`}
          style={{ width: `${percent}%` }}
        />
      </div>
    </div>
  );
}
