import { AlertCircle, CheckCircle2, Sparkles, X } from "lucide-react";
import type { AiDraftHandoffState, VoiceDraftMissingField } from "./types";

interface VoiceEvidenceBannerProps {
  handoff: AiDraftHandoffState | null;
  liveMissing?: VoiceDraftMissingField[];
  checked?: boolean;
  onCheckMissing?: () => void;
  onDismiss?: () => void;
}

export function VoiceEvidenceBanner({
  handoff,
  liveMissing,
  checked = false,
  onCheckMissing,
  onDismiss,
}: VoiceEvidenceBannerProps) {
  if (!handoff) return null;

  const missing = liveMissing ?? handoff.missingFields;
  const hasMissing = missing.length > 0;

  return (
    <div className="ai-form-checkbar" role="region" aria-label="Kiểm tra trường nháp AI">
      <div className="ai-form-checkbar-row">
        <div className="ai-form-checkbar-meta">
          <span className="ai-form-checkbar-tag">
            <Sparkles size={12} />
            Nháp AI
          </span>
          <span className={`ai-form-checkbar-status ${hasMissing ? "has-missing" : "is-ready"}`}>
            {hasMissing ? (
              <>
                <AlertCircle size={13} />
                Còn {missing.length} trường trống
              </>
            ) : (
              <>
                <CheckCircle2 size={13} />
                Đã đủ thông tin
              </>
            )}
          </span>
        </div>

        <div className="ai-form-checkbar-actions">
          {onCheckMissing && (
            <button
              type="button"
              className={`ai-check-btn ${checked ? "is-active" : ""} ${hasMissing ? "has-missing" : "is-ready"}`}
              onClick={onCheckMissing}
            >
              {hasMissing ? `Kiểm tra trường thiếu (${missing.length})` : "Kiểm tra trường thiếu"}
            </button>
          )}
          {onDismiss && (
            <button
              type="button"
              className="ai-check-dismiss"
              onClick={onDismiss}
              title="Ẩn thanh kiểm tra AI"
              aria-label="Ẩn thanh kiểm tra AI"
            >
              <X size={13} />
            </button>
          )}
        </div>
      </div>

      {checked && (
        <div className="ai-form-checkbar-panel">
          {hasMissing ? (
            <div className="ai-missing-chips">
              {missing.map((item) => (
                <div key={item.field} className="ai-missing-chip">
                  <span className="ai-missing-chip-label">{item.label}</span>
                  <span className="ai-missing-chip-hint">{item.suggestion}</span>
                </div>
              ))}
            </div>
          ) : (
            <div className="ai-ready-note">
              <CheckCircle2 size={13} />
              <span>Các trường cần thiết đã có dữ liệu. Bạn kiểm tra lại rồi tự bấm nút lưu/tạo.</span>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

export function focusFirstMissingField(selectorRoot?: string) {
  requestAnimationFrame(() => {
    const scope: ParentNode = selectorRoot
      ? document.querySelector(selectorRoot) ?? document
      : document;
    const el = scope.querySelector<HTMLElement>(
      ".is-missing input, .is-missing select, .is-missing textarea, input.is-missing, select.is-missing, textarea.is-missing",
    );
    if (el) {
      el.focus();
      el.scrollIntoView({ behavior: "smooth", block: "center" });
    }
  });
}
