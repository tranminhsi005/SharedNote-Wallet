import { ShieldCheck, Sparkles, X } from "lucide-react";
import { dateTime } from "../../lib/format";
import type { AiDraftHandoffState } from "./types";

type Props = {
  handoff: AiDraftHandoffState | null;
  onDismiss?: () => void;
};

export function VoiceEvidenceBanner({ handoff, onDismiss }: Props) {
  if (!handoff) return null;

  const requiredMissing = handoff.missingFields.filter((f) => f.required);
  const optionalMissing = handoff.missingFields.filter((f) => !f.required);

  return (
    <div className="ai-evidence-banner" role="note" aria-label="Bằng chứng giọng nói AI">
      <div className="ai-evidence-banner-head">
        <span className="ai-evidence-badge">
          <Sparkles size={13} />
          Bản nháp AI · Chờ bạn tự bấm xác nhận
        </span>
        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
          <span className="ai-source-tag">
            <ShieldCheck size={12} />
            {handoff.source === "gemini" ? "Gemini AI" : "Phân tích nội bộ"} ·{" "}
            {dateTime(handoff.createdAt)}
          </span>
          {onDismiss && (
            <button
              type="button"
              className="icon-btn"
              style={{ width: 26, height: 26 }}
              onClick={onDismiss}
              aria-label="Ẩn thông báo bản nháp AI"
            >
              <X size={13} />
            </button>
          )}
        </div>
      </div>

      <blockquote className="ai-evidence-quote">
        “{handoff.transcript}”
      </blockquote>

      {(requiredMissing.length > 0 || optionalMissing.length > 0) && (
        <div className="ai-missing-row">
          {requiredMissing.map((item) => (
            <span
              key={item.field}
              className="ai-missing-chip is-required"
              title={item.suggestion}
            >
              Thiếu bắt buộc: {item.label}
            </span>
          ))}
          {optionalMissing.map((item) => (
            <span
              key={item.field}
              className="ai-missing-chip is-missing"
              title={item.suggestion}
            >
              Còn thiếu (đề xuất): {item.label}
            </span>
          ))}
        </div>
      )}
    </div>
  );
}
