import { useEffect, useMemo, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import {
  AlertTriangle,
  ArrowRight,
  FileText,
  History,
  Mic,
  MicOff,
  RotateCcw,
  Share2,
  ShieldCheck,
  Sparkles,
  Trash2,
  Wallet as WalletIcon,
  X,
} from "lucide-react";
import { api } from "../../lib/apiClient";
import { dateTime } from "../../lib/format";
import type { ApiResponse, Note, Wallet } from "../../lib/types";
import { Button, Card, Select } from "../../components/ui";
import {
  clearVoiceEvidence,
  getVoiceEvidence,
  saveVoiceEvidence,
} from "./evidenceStorage";
import type {
  AiDraftHandoffState,
  VoiceDraftIntent,
  VoiceDraftMissingField,
  VoiceDraftPayload,
  VoiceDraftResponse,
  VoiceDraftTargetItem,
  VoiceEvidenceRecord,
} from "./types";
import { useVoiceRecognition } from "./useVoiceRecognition";

const SAMPLE_PROMPTS = [
  "Thêm cho tôi ghi chú Họp đồ án với nội dung chốt giao diện và phân quyền",
  "Tạo ví Du lịch số dư 5 triệu",
  "Chia sẻ ghi chú cho bạn a còng gmail chấm com quyền chỉnh sửa",
  "Chia sẻ ví gia đình cho minhsi@gmail.com",
];

function computeMissingFields(
  intent: VoiceDraftIntent,
  draft: VoiceDraftPayload,
): VoiceDraftMissingField[] {
  const list: VoiceDraftMissingField[] = [];
  if (intent === "create_note") {
    if (!draft.noteTitle?.trim()) {
      list.push({
        field: "noteTitle",
        label: "Tiêu đề ghi chú",
        required: true,
        suggestion: "Nhập tiêu đề cho ghi chú mới.",
      });
    }
    if (!draft.noteContent?.trim()) {
      list.push({
        field: "noteContent",
        label: "Nội dung ghi chú",
        required: false,
        suggestion: "Bạn chưa đọc nội dung; có thể bổ sung trước khi bấm Tạo.",
      });
    }
    if (!draft.noteExpiresAt) {
      list.push({
        field: "noteExpiresAt",
        label: "Thời hạn ghi chú",
        required: false,
        suggestion: "Tùy chọn: đặt ngày giờ hết hạn cho ghi chú.",
      });
    }
    if (!draft.noteColor) {
      list.push({
        field: "noteColor",
        label: "Màu nhãn ghi chú",
        required: false,
        suggestion: "Tùy chọn: chọn màu thẻ để phân biệt ghi chú.",
      });
    }
  } else if (intent === "create_wallet") {
    if (!draft.walletName?.trim()) {
      list.push({
        field: "walletName",
        label: "Tên ví",
        required: true,
        suggestion: "Nhập tên ví (ví dụ: Ví chi tiêu, Quỹ nhóm).",
      });
    }
    if (!draft.walletType?.trim()) {
      list.push({
        field: "walletType",
        label: "Loại ví",
        required: true,
        suggestion: "Chọn loại ví: Personal, Shared, Cash hoặc Bank.",
      });
    }
    if (!draft.walletCurrency?.trim()) {
      list.push({
        field: "walletCurrency",
        label: "Tiền tệ",
        required: true,
        suggestion: "Chọn tiền tệ: VND, USD hoặc EUR.",
      });
    }
    if (
      draft.walletInitialBalance === null ||
      draft.walletInitialBalance === undefined ||
      Number.isNaN(draft.walletInitialBalance)
    ) {
      list.push({
        field: "walletInitialBalance",
        label: "Số dư ban đầu",
        required: true,
        suggestion: "Nhập số dư khởi tạo cho ví (hoặc 0).",
      });
    }
    if (
      draft.walletMonthlyBudget === null ||
      draft.walletMonthlyBudget === undefined
    ) {
      list.push({
        field: "walletMonthlyBudget",
        label: "Ngân sách tháng",
        required: false,
        suggestion: "Tùy chọn: đặt hạn mức chi tiêu hàng tháng.",
      });
    }
    if (!draft.walletDescription?.trim()) {
      list.push({
        field: "walletDescription",
        label: "Mô tả ví",
        required: false,
        suggestion: "Tùy chọn: mô tả mục đích của ví.",
      });
    }
  } else if (intent === "share_note") {
    if (!draft.targetId) {
      list.push({
        field: "targetId",
        label: "Ghi chú cần chia sẻ",
        required: true,
        suggestion: "Chọn ghi chú bạn sở hữu để mở form chia sẻ.",
      });
    }
    if (!draft.shareUsernameOrEmail?.trim()) {
      list.push({
        field: "shareUsernameOrEmail",
        label: "Username hoặc Email",
        required: true,
        suggestion: "Nhập username hoặc email người nhận.",
      });
    }
    if (!draft.notePermission) {
      list.push({
        field: "notePermission",
        label: "Quyền truy cập",
        required: true,
        suggestion: "Chọn quyền Viewer (1), Commenter (2) hoặc Editor (3).",
      });
    }
  } else if (intent === "share_wallet") {
    if (!draft.targetId) {
      list.push({
        field: "targetId",
        label: "Ví cần chia sẻ",
        required: true,
        suggestion: "Chọn ví bạn làm chủ để mở form chia sẻ.",
      });
    }
    if (!draft.shareUsernameOrEmail?.trim()) {
      list.push({
        field: "shareUsernameOrEmail",
        label: "Username hoặc Email",
        required: true,
        suggestion: "Nhập username hoặc email thành viên.",
      });
    }
    if (!draft.walletRole) {
      list.push({
        field: "walletRole",
        label: "Vai trò thành viên",
        required: true,
        suggestion: "Chọn vai trò Editor (2) hoặc Viewer (3).",
      });
    }
  }
  return list;
}

function intentLabel(intent: VoiceDraftIntent): string {
  switch (intent) {
    case "create_note":
      return "Tạo ghi chú mới";
    case "create_wallet":
      return "Tạo ví mới";
    case "share_note":
      return "Chia sẻ ghi chú";
    case "share_wallet":
      return "Chia sẻ ví";
    default:
      return "Chưa xác định";
  }
}

export function VoiceAgentWidget({ currentUserKey }: { currentUserKey?: string }) {
  const location = useLocation();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);
  const [tab, setTab] = useState<"compose" | "evidence">("compose");
  const [analyzing, setAnalyzing] = useState(false);
  const [apiError, setApiError] = useState("");

  const [notesContext, setNotesContext] = useState<VoiceDraftTargetItem[]>([]);
  const [walletsContext, setWalletsContext] = useState<VoiceDraftTargetItem[]>([]);

  const [parsed, setParsed] = useState<VoiceDraftResponse | null>(null);
  const [editableDraft, setEditableDraft] = useState<VoiceDraftPayload>({});
  const [editableIntent, setEditableIntent] = useState<VoiceDraftIntent>("unknown");

  const [history, setHistory] = useState<VoiceEvidenceRecord[]>(() =>
    getVoiceEvidence(currentUserKey),
  );

  const voice = useVoiceRecognition();

  useEffect(() => {
    setHistory(getVoiceEvidence(currentUserKey));
  }, [currentUserKey]);

  useEffect(() => {
    if (!open) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        voice.stop();
        setOpen(false);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, voice]);

  const liveMissingFields = useMemo(
    () => computeMissingFields(editableIntent, editableDraft),
    [editableIntent, editableDraft],
  );

  const requiredMissing = liveMissingFields.filter((f) => f.required);
  const optionalMissing = liveMissingFields.filter((f) => !f.required);

  const manageableNotes = useMemo(
    () => notesContext.filter((n) => n.canManage),
    [notesContext],
  );
  const manageableWallets = useMemo(
    () => walletsContext.filter((w) => w.canManage),
    [walletsContext],
  );

  const fetchTargetContext = async () => {
    const [notesRes, walletsRes] = await Promise.allSettled([
      api.get<any>("/notes", {
        params: { page: 1, pageSize: 50, sortBy: "updatedAt", sortDirection: "desc" },
      }),
      api.get<Wallet[] | ApiResponse<Wallet[]>>("/wallets"),
    ]);

    let notesList: VoiceDraftTargetItem[] = [];
    if (notesRes.status === "fulfilled") {
      const raw = notesRes.value.data;
      const items: Note[] = raw?.items ?? raw?.data ?? [];
      if (Array.isArray(items)) {
        notesList = items.map((n) => ({
          id: n.id,
          name: n.title || "Không tiêu đề",
          canManage: Boolean(n.canManage ?? n.isOwner),
        }));
      }
    }

    let walletsList: VoiceDraftTargetItem[] = [];
    if (walletsRes.status === "fulfilled") {
      const raw = walletsRes.value.data;
      const items: Wallet[] = Array.isArray(raw) ? raw : raw?.data ?? [];
      if (Array.isArray(items)) {
        walletsList = items.map((w) => ({
          id: w.id,
          name: w.name,
          canManage: Boolean(w.canManage),
        }));
      }
    }

    setNotesContext(notesList);
    setWalletsContext(walletsList);
    return { notesList, walletsList };
  };

  const handleAnalyze = async () => {
    const rawText = [voice.transcript, voice.interimTranscript]
      .filter(Boolean)
      .join(" ")
      .trim();
    if (!rawText) {
      setApiError("Vui lòng bấm Micro để nói hoặc nhập câu lệnh trước khi phân tích.");
      return;
    }

    if (voice.listening) {
      voice.stop();
      voice.setTranscript(rawText);
    }

    setApiError("");
    setAnalyzing(true);
    try {
      const { notesList, walletsList } = await fetchTargetContext();
      // Only calls pure NLU parsing endpoint — NEVER auto-creates or auto-shares
      const response = await api.post<ApiResponse<VoiceDraftResponse>>(
        "/ai/voice-draft",
        {
          transcript: rawText,
          currentPath: location.pathname,
          notes: notesList,
          wallets: walletsList,
        },
      );
      const data = response.data.data;
      setParsed(data);
      setEditableIntent(data.intent);
      setEditableDraft(data.draft ?? {});
    } catch (err: any) {
      setApiError(
        err?.response?.data?.message ||
          "Không thể phân tích câu lệnh lúc này. Vui lòng thử lại.",
      );
    } finally {
      setAnalyzing(false);
    }
  };

  const handleReset = () => {
    voice.reset();
    setParsed(null);
    setEditableDraft({});
    setEditableIntent("unknown");
    setApiError("");
  };

  const handleOpenNativeForm = () => {
    if (!parsed || editableIntent === "unknown") return;
    if (
      (editableIntent === "share_note" || editableIntent === "share_wallet") &&
      !editableDraft.targetId
    ) {
      setApiError(
        editableIntent === "share_note"
          ? "Vui lòng chọn ghi chú cần chia sẻ trước khi mở form."
          : "Vui lòng chọn ví cần chia sẻ trước khi mở form.",
      );
      return;
    }

    const now = new Date().toISOString();
    const record: VoiceEvidenceRecord = {
      id:
        typeof crypto !== "undefined" && "randomUUID" in crypto
          ? crypto.randomUUID()
          : `${Date.now()}`,
      createdAt: now,
      transcript: parsed.transcript,
      intent: editableIntent,
      summary: parsed.summary,
      source: parsed.source,
      targetName: editableDraft.targetName ?? editableDraft.noteTitle ?? editableDraft.walletName,
      missingFields: liveMissingFields,
    };

    const updated = saveVoiceEvidence(record, currentUserKey);
    setHistory(updated);

    const handoff: AiDraftHandoffState = {
      intent: editableIntent,
      transcript: parsed.transcript,
      createdAt: now,
      source: parsed.source,
      draft: editableDraft,
      missingFields: liveMissingFields,
    };

    setOpen(false);
    if (editableIntent === "create_note") {
      navigate("/notes", { state: { aiDraft: handoff } });
    } else if (editableIntent === "create_wallet") {
      navigate("/wallets", { state: { aiDraft: handoff } });
    } else if (editableIntent === "share_note") {
      navigate(`/notes/${editableDraft.targetId}`, { state: { aiDraft: handoff } });
    } else if (editableIntent === "share_wallet") {
      navigate(`/wallets/${editableDraft.targetId}/settings`, {
        state: { aiDraft: handoff },
      });
    }
  };

  const closeModal = () => {
    voice.stop();
    setOpen(false);
  };

  return (
    <>
      <button
        type="button"
        className={`ai-neon-orb ${voice.listening ? "is-listening" : ""}`}
        onClick={() => setOpen(true)}
        aria-label="Mở trợ lý giọng nói AI"
        title="Trợ lý AI giọng nói (Tạo nháp & Chia sẻ)"
      >
        <span className="ai-neon-orb-ring" aria-hidden="true" />
        <span className="ai-neon-orb-core" aria-hidden="true">
          {voice.listening ? <Mic size={22} /> : <Sparkles size={22} />}
        </span>
      </button>

      {open && (
        <div
          className="overlay"
          style={{ display: "grid", placeItems: "center" }}
          onClick={(e) => {
            if (e.target === e.currentTarget) closeModal();
          }}
        >
          <Card
            className="ai-agent-modal"
            role="dialog"
            aria-modal="true"
            aria-labelledby="ai-agent-title"
            style={{ width: "min(680px, calc(100% - 28px))" }}
          >
            <div className="ai-agent-header">
              <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
                <span className="ai-agent-avatar" aria-hidden="true">
                  <Sparkles size={18} />
                </span>
                <div>
                  <h2 id="ai-agent-title" className="h2" style={{ margin: 0 }}>
                    Trợ lý Giọng nói AI
                  </h2>
                  <small className="muted">
                    Chỉ tạo bản nháp &amp; điền sẵn form · Bạn luôn là người bấm xác nhận cuối cùng
                  </small>
                </div>
              </div>
              <button
                type="button"
                className="icon-btn"
                onClick={closeModal}
                aria-label="Đóng trợ lý AI"
              >
                <X size={16} />
              </button>
            </div>

            <div className="ai-agent-tabs" role="tablist">
              <button
                type="button"
                role="tab"
                aria-selected={tab === "compose"}
                className={`btn ${tab === "compose" ? "btn-secondary" : "btn-ghost"}`}
                onClick={() => setTab("compose")}
              >
                <Mic size={15} /> Ghi âm &amp; Nháp
              </button>
              <button
                type="button"
                role="tab"
                aria-selected={tab === "evidence"}
                className={`btn ${tab === "evidence" ? "btn-secondary" : "btn-ghost"}`}
                onClick={() => setTab("evidence")}
              >
                <History size={15} /> Bằng chứng ({history.length})
              </button>
            </div>

            {tab === "compose" ? (
              <div className="ai-agent-body">
                <div className="ai-mic-panel">
                  <button
                    type="button"
                    className={`ai-mic-btn ${voice.listening ? "is-listening" : ""}`}
                    onClick={() => (voice.listening ? voice.stop() : voice.start())}
                    disabled={!voice.supported && !voice.listening}
                  >
                    {voice.listening ? <MicOff size={20} /> : <Mic size={20} />}
                    <span>
                      {voice.listening ? "Dừng ghi âm" : "Bấm để nói tiếng Việt"}
                    </span>
                  </button>

                  {voice.listening ? (
                    <div className="ai-wave" aria-hidden="true">
                      <span />
                      <span />
                      <span />
                      <span />
                      <span />
                    </div>
                  ) : (
                    <span className="muted" style={{ fontSize: 12.5 }}>
                      {voice.supported
                        ? "Hỗ trợ: Tạo ghi chú, Tạo ví, Chia sẻ ghi chú / ví"
                        : "Trình duyệt chưa hỗ trợ Web Speech — bạn có thể gõ bên dưới"}
                    </span>
                  )}

                  {(voice.transcript || parsed) && (
                    <Button
                      variant="ghost"
                      type="button"
                      onClick={handleReset}
                      style={{ marginLeft: "auto", padding: "8px 12px" }}
                    >
                      <RotateCcw size={14} /> Làm mới
                    </Button>
                  )}
                </div>

                {voice.error && <div className="inline-error">{voice.error}</div>}

                <label style={{ display: "grid", gap: 6 }}>
                  <span className="label">
                    Văn bản đã đọc (lưu làm bằng chứng nguyên văn)
                  </span>
                  <textarea
                    className="textarea"
                    rows={3}
                    placeholder="Ví dụ: Thêm cho tôi ghi chú abc với nội dung xyz..."
                    value={
                      voice.listening && voice.interimTranscript
                        ? `${voice.transcript} ${voice.interimTranscript}`.trim()
                        : voice.transcript
                    }
                    onChange={(e) => {
                      if (voice.listening) voice.stop();
                      voice.setTranscript(e.target.value);
                    }}
                  />
                </label>

                {!parsed && (
                  <div className="ai-sample-row">
                    {SAMPLE_PROMPTS.map((sample) => (
                      <button
                        key={sample}
                        type="button"
                        className="ai-sample-chip"
                        onClick={() => {
                          setApiError("");
                          voice.setTranscript(sample);
                        }}
                      >
                        “{sample}”
                      </button>
                    ))}
                  </div>
                )}

                {apiError && <div className="inline-error">{apiError}</div>}

                <div style={{ display: "flex", justifyContent: "flex-end", gap: 10 }}>
                  <Button
                    type="button"
                    disabled={analyzing || (!voice.transcript.trim() && !voice.interimTranscript.trim())}
                    onClick={() => void handleAnalyze()}
                  >
                    <Sparkles size={15} />
                    {analyzing ? "Đang phân tích..." : "Phân tích bản nháp"}
                  </Button>
                </div>

                {parsed && (
                  <div className="ai-draft-result">
                    <div className="ai-evidence-banner">
                      <div className="ai-evidence-banner-head">
                        <span className="ai-evidence-badge">
                          <ShieldCheck size={13} />
                          Bằng chứng giọng nói nguyên văn
                        </span>
                        <span className="ai-source-tag">
                          {parsed.source === "gemini" ? "Gemini AI" : "Phân tích nội bộ"}
                        </span>
                      </div>
                      <blockquote className="ai-evidence-quote">
                        “{parsed.transcript}”
                      </blockquote>
                    </div>

                    {parsed.warnings.length > 0 && (
                      <div className="ai-warning-box">
                        <AlertTriangle size={15} />
                        <div>
                          {parsed.warnings.map((w, i) => (
                            <div key={i}>{w}</div>
                          ))}
                        </div>
                      </div>
                    )}

                    <div className="ai-missing-panel">
                      <div className="ai-missing-panel-head">
                        <strong>
                          Trạng thái các trường ({intentLabel(editableIntent)})
                        </strong>
                        <small className="muted">
                          AI không tự đoán các trường bạn chưa đọc
                        </small>
                      </div>
                      {liveMissingFields.length === 0 ? (
                        <span className="ai-missing-chip is-ok">
                          Đủ thông tin tối thiểu — sẵn sàng mở form để bạn xác nhận
                        </span>
                      ) : (
                        <div className="ai-missing-list">
                          {requiredMissing.map((item) => (
                            <div key={item.field} className="ai-missing-item is-required">
                              <span className="ai-missing-chip is-required">
                                Thiếu bắt buộc: {item.label}
                              </span>
                              <small>{item.suggestion}</small>
                            </div>
                          ))}
                          {optionalMissing.map((item) => (
                            <div key={item.field} className="ai-missing-item is-optional">
                              <span className="ai-missing-chip is-optional">
                                Đề xuất thêm: {item.label}
                              </span>
                              <small>{item.suggestion}</small>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>

                    <div className="ai-preview-form">
                      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 10 }}>
                        <strong style={{ fontSize: 14 }}>Xem trước bản nháp</strong>
                        <Select
                          value={editableIntent}
                          onChange={(e) =>
                            setEditableIntent(e.target.value as VoiceDraftIntent)
                          }
                          style={{ width: 200 }}
                          aria-label="Chọn loại bản nháp"
                        >
                          <option value="create_note">Tạo ghi chú</option>
                          <option value="create_wallet">Tạo ví</option>
                          <option value="share_note">Chia sẻ ghi chú</option>
                          <option value="share_wallet">Chia sẻ ví</option>
                          <option value="unknown">Chưa xác định</option>
                        </Select>
                      </div>

                      {editableIntent === "create_note" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Tiêu đề</span>
                            <input
                              className="input"
                              placeholder="Chưa có — nhập tiêu đề..."
                              value={editableDraft.noteTitle ?? ""}
                              onChange={(e) =>
                                setEditableDraft({ ...editableDraft, noteTitle: e.target.value })
                              }
                            />
                          </label>
                          <label>
                            <span className="label">Nội dung</span>
                            <textarea
                              className="textarea"
                              rows={2}
                              placeholder="Chưa đọc nội dung (tùy chọn bổ sung)..."
                              value={editableDraft.noteContent ?? ""}
                              onChange={(e) =>
                                setEditableDraft({ ...editableDraft, noteContent: e.target.value })
                              }
                            />
                          </label>
                        </div>
                      )}

                      {editableIntent === "create_wallet" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Tên ví (bắt buộc)</span>
                            <input
                              className="input"
                              placeholder="Chưa có — nhập tên ví..."
                              value={editableDraft.walletName ?? ""}
                              onChange={(e) =>
                                setEditableDraft({ ...editableDraft, walletName: e.target.value })
                              }
                            />
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Loại ví (bắt buộc)</span>
                              <Select
                                value={editableDraft.walletType ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    walletType: e.target.value || null,
                                  })
                                }
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="Personal">Personal</option>
                                <option value="Shared">Shared</option>
                                <option value="Cash">Cash</option>
                                <option value="Bank">Bank</option>
                              </Select>
                            </label>
                            <label>
                              <span className="label">Tiền tệ (bắt buộc)</span>
                              <Select
                                value={editableDraft.walletCurrency ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    walletCurrency: e.target.value || null,
                                  })
                                }
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="VND">VND</option>
                                <option value="USD">USD</option>
                                <option value="EUR">EUR</option>
                              </Select>
                            </label>
                          </div>
                          <label>
                            <span className="label">Số dư ban đầu (bắt buộc)</span>
                            <input
                              className="input"
                              type="number"
                              placeholder="Chưa có — nhập số dư..."
                              value={
                                editableDraft.walletInitialBalance === null ||
                                editableDraft.walletInitialBalance === undefined
                                  ? ""
                                  : String(editableDraft.walletInitialBalance)
                              }
                              onChange={(e) =>
                                setEditableDraft({
                                  ...editableDraft,
                                  walletInitialBalance:
                                    e.target.value === "" ? null : Number(e.target.value),
                                })
                              }
                            />
                          </label>
                        </div>
                      )}

                      {editableIntent === "share_note" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ghi chú cần chia sẻ</span>
                            <Select
                              value={editableDraft.targetId ?? ""}
                              onChange={(e) => {
                                const hit = manageableNotes.find((n) => n.id === e.target.value);
                                setEditableDraft({
                                  ...editableDraft,
                                  targetType: "note",
                                  targetId: e.target.value || null,
                                  targetName: hit?.name ?? null,
                                });
                              }}
                            >
                              <option value="">-- Chọn ghi chú bạn sở hữu --</option>
                              {manageableNotes.map((n) => (
                                <option key={n.id} value={n.id}>
                                  {n.name}
                                </option>
                              ))}
                            </Select>
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Username hoặc Email</span>
                              <input
                                className="input"
                                placeholder="username hoặc email..."
                                value={editableDraft.shareUsernameOrEmail ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    shareUsernameOrEmail: e.target.value,
                                  })
                                }
                              />
                            </label>
                            <label>
                              <span className="label">Quyền truy cập</span>
                              <Select
                                value={
                                  editableDraft.notePermission
                                    ? String(editableDraft.notePermission)
                                    : ""
                                }
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    notePermission: e.target.value
                                      ? Number(e.target.value)
                                      : null,
                                  })
                                }
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="1">Viewer (Chỉ xem)</option>
                                <option value="2">Commenter (Bình luận)</option>
                                <option value="3">Editor (Chỉnh sửa)</option>
                              </Select>
                            </label>
                          </div>
                        </div>
                      )}

                      {editableIntent === "share_wallet" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ví cần chia sẻ</span>
                            <Select
                              value={editableDraft.targetId ?? ""}
                              onChange={(e) => {
                                const hit = manageableWallets.find((w) => w.id === e.target.value);
                                setEditableDraft({
                                  ...editableDraft,
                                  targetType: "wallet",
                                  targetId: e.target.value || null,
                                  targetName: hit?.name ?? null,
                                });
                              }}
                            >
                              <option value="">-- Chọn ví bạn làm chủ --</option>
                              {manageableWallets.map((w) => (
                                <option key={w.id} value={w.id}>
                                  {w.name}
                                </option>
                              ))}
                            </Select>
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Username hoặc Email</span>
                              <input
                                className="input"
                                placeholder="username hoặc email..."
                                value={editableDraft.shareUsernameOrEmail ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    shareUsernameOrEmail: e.target.value,
                                  })
                                }
                              />
                            </label>
                            <label>
                              <span className="label">Vai trò thành viên</span>
                              <Select
                                value={
                                  editableDraft.walletRole ? String(editableDraft.walletRole) : ""
                                }
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    walletRole: e.target.value ? Number(e.target.value) : null,
                                  })
                                }
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="2">Editor (Chỉnh sửa)</option>
                                <option value="3">Viewer (Chỉ xem)</option>
                              </Select>
                            </label>
                          </div>
                        </div>
                      )}
                    </div>

                    <div className="form-actions">
                      <Button variant="ghost" type="button" onClick={closeModal}>
                        Đóng
                      </Button>
                      <Button
                        type="button"
                        disabled={editableIntent === "unknown"}
                        onClick={handleOpenNativeForm}
                      >
                        {editableIntent === "create_note" && (
                          <>
                            <FileText size={15} /> Mở form Tạo ghi chú
                          </>
                        )}
                        {editableIntent === "create_wallet" && (
                          <>
                            <WalletIcon size={15} /> Mở form Tạo ví
                          </>
                        )}
                        {(editableIntent === "share_note" ||
                          editableIntent === "share_wallet") && (
                          <>
                            <Share2 size={15} /> Mở form Chia sẻ
                          </>
                        )}
                        {editableIntent === "unknown" && "Chưa thể mở form"}
                        <ArrowRight size={15} />
                      </Button>
                    </div>
                  </div>
                )}
              </div>
            ) : (
              <div className="ai-agent-body">
                <div
                  style={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "center",
                  }}
                >
                  <small className="muted">
                    Lưu tối đa 30 bản ghi giọng nói gần nhất trên trình duyệt
                  </small>
                  {history.length > 0 && (
                    <Button
                      variant="ghost"
                      type="button"
                      onClick={() => {
                        clearVoiceEvidence(currentUserKey);
                        setHistory([]);
                      }}
                    >
                      <Trash2 size={14} /> Xóa lịch sử
                    </Button>
                  )}
                </div>

                {history.length === 0 ? (
                  <div className="ai-evidence-empty">
                    Chưa có bằng chứng giọng nói nào được lưu.
                  </div>
                ) : (
                  <div className="list" style={{ maxHeight: 360, overflowY: "auto" }}>
                    {history.map((item) => (
                      <div key={item.id} className="ai-history-row">
                        <div className="ai-evidence-banner-head">
                          <span className="badge badge-accent">
                            {intentLabel(item.intent)}
                          </span>
                          <small className="muted">
                            {item.source === "gemini" ? "Gemini AI" : "Nội bộ"} ·{" "}
                            {dateTime(item.createdAt)}
                          </small>
                        </div>
                        <blockquote className="ai-evidence-quote" style={{ marginTop: 6 }}>
                          “{item.transcript}”
                        </blockquote>
                        <small className="muted" style={{ display: "block", marginTop: 6 }}>
                          {item.summary}
                        </small>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}
          </Card>
        </div>
      )}
    </>
  );
}
