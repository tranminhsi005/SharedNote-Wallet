import { useEffect, useMemo, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import {
  AlertTriangle,
  ArrowRight,
  CheckSquare,
  FileText,
  History,
  MessageCircle,
  Mic,
  MicOff,
  RotateCcw,
  Share2,
  ShieldCheck,
  Sparkles,
  Trash2,
  User as UserIcon,
  Wallet as WalletIcon,
  X,
} from "lucide-react";
import { api } from "../../lib/apiClient";
import { dateTime } from "../../lib/format";
import type { ApiResponse, Note, Todo, Transaction, Wallet } from "../../lib/types";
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
  VoiceDraftTodoItem,
  VoiceDraftTransactionItem,
  VoiceEvidenceRecord,
} from "./types";
import { useVoiceRecognition } from "./useVoiceRecognition";

const SAMPLE_PROMPTS = [
  "Thêm cho tôi ghi chú Họp đồ án với nội dung chốt slide",
  "Sửa ghi chú Họp đồ án nội dung mới hoàn thiện báo cáo",
  "Thêm công việc Nộp bài trong ghi chú Họp đồ án",
  "Chi 50k tiền cà phê",
  "Chuyển tiền 1 triệu từ ví Tiền mặt sang ví Tiết kiệm",
  "Chia sẻ ghi chú Họp đồ án cho minhsi@gmail.com",
];

function computeMissingFields(
  intent: VoiceDraftIntent,
  draft: VoiceDraftPayload,
): VoiceDraftMissingField[] {
  const list: VoiceDraftMissingField[] = [];
  switch (intent) {
    case "create_note":
      if (!draft.noteTitle?.trim())
        list.push({ field: "noteTitle", label: "Tiêu đề ghi chú", required: true, suggestion: "Nhập tiêu đề cho ghi chú mới." });
      if (!draft.noteContent?.trim())
        list.push({ field: "noteContent", label: "Nội dung ghi chú", required: false, suggestion: "Bạn chưa đọc nội dung; bổ sung trước khi bấm Tạo." });
      if (!draft.noteExpiresAt)
        list.push({ field: "noteExpiresAt", label: "Thời hạn ghi chú", required: false, suggestion: "Tùy chọn: đặt ngày giờ hết hạn trong tương lai." });
      if (!draft.noteColor)
        list.push({ field: "noteColor", label: "Màu nhãn ghi chú", required: false, suggestion: "Tùy chọn: chọn màu thẻ." });
      break;

    case "update_note":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ghi chú cần sửa", required: true, suggestion: "Chọn ghi chú bạn muốn chỉnh sửa." });
      if (!draft.noteTitle?.trim())
        list.push({ field: "noteTitle", label: "Tiêu đề mới", required: false, suggestion: "Giữ tiêu đề cũ hoặc nhập tiêu đề mới." });
      if (!draft.noteContent?.trim())
        list.push({ field: "noteContent", label: "Nội dung mới", required: false, suggestion: "Giữ nội dung cũ hoặc nhập nội dung mới." });
      break;

    case "share_note":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ghi chú cần chia sẻ", required: true, suggestion: "Chọn ghi chú bạn sở hữu." });
      if (!draft.shareUsernameOrEmail?.trim())
        list.push({ field: "shareUsernameOrEmail", label: "Username hoặc Email", required: true, suggestion: "Nhập username hoặc email người nhận." });
      if (!draft.notePermission)
        list.push({ field: "notePermission", label: "Quyền truy cập", required: true, suggestion: "Chọn Viewer (1), Commenter (2) hoặc Editor (3)." });
      break;

    case "add_comment":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ghi chú bình luận", required: true, suggestion: "Chọn ghi chú muốn bình luận." });
      if (!draft.commentContent?.trim())
        list.push({ field: "commentContent", label: "Nội dung bình luận", required: true, suggestion: "Nhập nội dung bình luận." });
      break;

    case "create_todo":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ghi chú gắn công việc", required: true, suggestion: "Chọn ghi chú chứa công việc này." });
      if (!draft.todoTitle?.trim())
        list.push({ field: "todoTitle", label: "Tên công việc", required: true, suggestion: "Nhập tên công việc cần làm." });
      if (!draft.todoPriority)
        list.push({ field: "todoPriority", label: "Mức độ ưu tiên", required: false, suggestion: "Chọn Thấp, Trung bình, Cao hoặc Khẩn cấp." });
      if (!draft.todoDueDate)
        list.push({ field: "todoDueDate", label: "Hạn hoàn thành", required: false, suggestion: "Tùy chọn: đặt thời hạn trong tương lai." });
      break;

    case "update_todo":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ghi chú chứa công việc", required: true, suggestion: "Chọn ghi chú chứa công việc." });
      if (!draft.todoId)
        list.push({ field: "todoId", label: "Công việc cần sửa", required: true, suggestion: "Chọn công việc cần chỉnh sửa." });
      if (!draft.todoTitle?.trim())
        list.push({ field: "todoTitle", label: "Tên công việc mới", required: false, suggestion: "Nhập tên mới nếu muốn thay đổi." });
      break;

    case "create_wallet":
      if (!draft.walletName?.trim())
        list.push({ field: "walletName", label: "Tên ví", required: true, suggestion: "Nhập tên ví." });
      if (!draft.walletType?.trim())
        list.push({ field: "walletType", label: "Loại ví", required: true, suggestion: "Chọn Personal, Shared, Cash hoặc Bank." });
      if (!draft.walletCurrency?.trim())
        list.push({ field: "walletCurrency", label: "Tiền tệ", required: true, suggestion: "Chọn VND, USD hoặc EUR." });
      if (draft.walletInitialBalance === null || draft.walletInitialBalance === undefined || Number.isNaN(draft.walletInitialBalance))
        list.push({ field: "walletInitialBalance", label: "Số dư ban đầu", required: true, suggestion: "Nhập số dư khởi tạo (hoặc 0)." });
      if (draft.walletMonthlyBudget === null || draft.walletMonthlyBudget === undefined)
        list.push({ field: "walletMonthlyBudget", label: "Ngân sách tháng", required: false, suggestion: "Tùy chọn: đặt hạn mức chi tiêu tháng." });
      if (!draft.walletDescription?.trim())
        list.push({ field: "walletDescription", label: "Mô tả ví", required: false, suggestion: "Tùy chọn: mô tả mục đích ví." });
      break;

    case "update_wallet":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ví cần chỉnh sửa", required: true, suggestion: "Chọn ví bạn làm chủ." });
      if (!draft.walletName?.trim())
        list.push({ field: "walletName", label: "Tên ví mới", required: false, suggestion: "Giữ tên cũ hoặc nhập tên mới." });
      if (!draft.walletDescription?.trim())
        list.push({ field: "walletDescription", label: "Mô tả mới", required: false, suggestion: "Tùy chọn cập nhật mô tả." });
      break;

    case "share_wallet":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ví cần chia sẻ", required: true, suggestion: "Chọn ví bạn làm chủ." });
      if (!draft.shareUsernameOrEmail?.trim())
        list.push({ field: "shareUsernameOrEmail", label: "Username hoặc Email", required: true, suggestion: "Nhập username hoặc email thành viên." });
      if (!draft.walletRole)
        list.push({ field: "walletRole", label: "Vai trò thành viên", required: true, suggestion: "Chọn Editor (2) hoặc Viewer (3)." });
      break;

    case "create_transaction":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ví ghi giao dịch", required: true, suggestion: "Chọn ví để ghi nhận thu/chi." });
      if (!draft.transactionType)
        list.push({ field: "transactionType", label: "Loại giao dịch", required: true, suggestion: "Chọn Thu nhập (1) hoặc Chi phí (2)." });
      if (!draft.transactionAmount || draft.transactionAmount <= 0)
        list.push({ field: "transactionAmount", label: "Số tiền", required: true, suggestion: "Nhập số tiền lớn hơn 0." });
      if (!draft.transactionDescription?.trim())
        list.push({ field: "transactionDescription", label: "Nội dung giao dịch", required: true, suggestion: "Nhập nội dung khoản thu/chi." });
      break;

    case "update_transaction":
      if (!draft.targetId)
        list.push({ field: "targetId", label: "Ví chứa giao dịch", required: true, suggestion: "Chọn ví chứa giao dịch." });
      if (!draft.transactionId)
        list.push({ field: "transactionId", label: "Giao dịch cần sửa", required: true, suggestion: "Chọn giao dịch cần cập nhật." });
      break;

    case "create_transfer":
      if (!draft.fromWalletId)
        list.push({ field: "fromWalletId", label: "Ví nguồn", required: true, suggestion: "Chọn ví chuyển tiền đi." });
      if (!draft.toWalletId)
        list.push({ field: "toWalletId", label: "Ví đích", required: true, suggestion: "Chọn ví nhận tiền (cùng tiền tệ)." });
      if (!draft.transferAmount || draft.transferAmount <= 0)
        list.push({ field: "transferAmount", label: "Số tiền chuyển", required: true, suggestion: "Nhập số tiền muốn chuyển." });
      if (!draft.transferDescription?.trim())
        list.push({ field: "transferDescription", label: "Mô tả chuyển tiền", required: false, suggestion: "Tùy chọn: lý do chuyển tiền." });
      break;

    case "update_profile":
      if (!draft.profileFullName?.trim())
        list.push({ field: "profileFullName", label: "Họ và tên", required: false, suggestion: "Nhập họ tên nếu muốn thay đổi." });
      if (!draft.profileAddress?.trim())
        list.push({ field: "profileAddress", label: "Địa chỉ", required: false, suggestion: "Nhập địa chỉ nếu muốn thay đổi." });
      if (!draft.profileDateOfBirth?.trim())
        list.push({ field: "profileDateOfBirth", label: "Ngày sinh", required: false, suggestion: "Chọn ngày sinh nếu muốn cập nhật." });
      break;
  }
  return list;
}

function intentLabel(intent: VoiceDraftIntent): string {
  switch (intent) {
    case "create_note": return "Tạo ghi chú";
    case "update_note": return "Sửa ghi chú";
    case "share_note": return "Chia sẻ ghi chú";
    case "add_comment": return "Bình luận ghi chú";
    case "create_todo": return "Thêm công việc (Todo)";
    case "update_todo": return "Sửa công việc (Todo)";
    case "create_wallet": return "Tạo ví mới";
    case "update_wallet": return "Chỉnh sửa ví";
    case "share_wallet": return "Chia sẻ ví";
    case "create_transaction": return "Thêm giao dịch thu/chi";
    case "update_transaction": return "Cập nhật giao dịch";
    case "create_transfer": return "Chuyển tiền liên ví";
    case "update_profile": return "Cập nhật hồ sơ";
    default: return "Chưa xác định";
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
  const [todosContext, setTodosContext] = useState<VoiceDraftTodoItem[]>([]);
  const [txContext, setTxContext] = useState<VoiceDraftTransactionItem[]>([]);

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

  const missingSet = useMemo(
    () => new Set(liveMissingFields.map((f) => f.field)),
    [liveMissingFields],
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
    const activeNoteMatch = location.pathname.match(/^\/notes\/([0-9a-f-]{36})/i);
    const activeWalletMatch = location.pathname.match(/^\/wallets\/([0-9a-f-]{36})/i);

    const [notesRes, walletsRes, todosRes, txRes] = await Promise.allSettled([
      api.get<any>("/notes", {
        params: { page: 1, pageSize: 50, sortBy: "updatedAt", sortDirection: "desc" },
      }),
      api.get<Wallet[] | ApiResponse<Wallet[]>>("/wallets"),
      activeNoteMatch
        ? api.get<any>(`/notes/${activeNoteMatch[1]}/todos`)
        : Promise.resolve(null),
      activeWalletMatch
        ? api.get<any>(`/wallets/${activeWalletMatch[1]}/transactions`, {
            params: { page: 1, pageSize: 30 },
          })
        : Promise.resolve(null),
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

    let todosList: VoiceDraftTodoItem[] = [];
    if (todosRes.status === "fulfilled" && todosRes.value) {
      const raw = todosRes.value.data;
      const items: Todo[] = Array.isArray(raw) ? raw : raw?.data ?? [];
      if (Array.isArray(items)) {
        todosList = items.map((t) => ({ id: t.id, noteId: t.noteId, title: t.title }));
      }
    }

    let txList: VoiceDraftTransactionItem[] = [];
    if (txRes.status === "fulfilled" && txRes.value) {
      const raw = txRes.value.data;
      const items: Transaction[] = raw?.items ?? raw?.data ?? [];
      if (Array.isArray(items)) {
        txList = items.map((tx) => ({
          id: tx.id,
          walletId: tx.walletId,
          description: tx.description || "",
          amount: tx.amount,
          type: tx.type,
        }));
      }
    }

    setNotesContext(notesList);
    setWalletsContext(walletsList);
    setTodosContext(todosList);
    setTxContext(txList);
    return { notesList, walletsList, todosList, txList };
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
      const { notesList, walletsList, todosList, txList } = await fetchTargetContext();
      // Pure NLU parsing call — NEVER auto-creates, edits, or shares
      const response = await api.post<ApiResponse<VoiceDraftResponse>>(
        "/ai/voice-draft",
        {
          transcript: rawText,
          currentPath: location.pathname,
          clientNowIso: new Date().toISOString(),
          notes: notesList,
          wallets: walletsList,
          todos: todosList,
          transactions: txList,
        },
      );
      const data = response.data.data;
      setParsed(data);
      setEditableIntent(data.intent);
      setEditableDraft(data.draft ?? {});
    } catch (err: any) {
      setApiError(
        err?.response?.data?.detail ||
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

    const needsNoteTarget =
      editableIntent === "update_note" ||
      editableIntent === "share_note" ||
      editableIntent === "add_comment" ||
      editableIntent === "update_todo";
    const needsWalletTarget =
      editableIntent === "update_wallet" ||
      editableIntent === "share_wallet" ||
      editableIntent === "create_transaction" ||
      editableIntent === "update_transaction";

    if (needsNoteTarget && !editableDraft.targetId) {
      setApiError("Vui lòng chọn ghi chú cần thao tác trước khi mở form.");
      return;
    }
    if (needsWalletTarget && !editableDraft.targetId) {
      setApiError("Vui lòng chọn ví cần thao tác trước khi mở form.");
      return;
    }
    if (editableIntent === "create_transfer" && !editableDraft.fromWalletId && !editableDraft.targetId) {
      setApiError("Vui lòng chọn ví nguồn để mở form chuyển tiền.");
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
      targetName:
        editableDraft.targetName ??
        editableDraft.noteTitle ??
        editableDraft.todoTitle ??
        editableDraft.walletName,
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
    switch (editableIntent) {
      case "create_note":
        navigate("/notes", { state: { aiDraft: handoff } });
        break;
      case "update_note":
      case "share_note":
      case "add_comment":
      case "update_todo":
        navigate(`/notes/${editableDraft.targetId}`, { state: { aiDraft: handoff } });
        break;
      case "create_todo":
        if (editableDraft.targetId) {
          navigate(`/notes/${editableDraft.targetId}`, { state: { aiDraft: handoff } });
        } else {
          navigate("/todos", { state: { aiDraft: handoff } });
        }
        break;
      case "create_wallet":
        navigate("/wallets", { state: { aiDraft: handoff } });
        break;
      case "update_wallet":
      case "create_transaction":
      case "update_transaction":
        navigate(`/wallets/${editableDraft.targetId}`, { state: { aiDraft: handoff } });
        break;
      case "create_transfer": {
        const srcWallet = editableDraft.fromWalletId || editableDraft.targetId;
        navigate(`/wallets/${srcWallet}`, { state: { aiDraft: handoff } });
        break;
      }
      case "share_wallet":
        navigate(`/wallets/${editableDraft.targetId}/settings`, {
          state: { aiDraft: handoff },
        });
        break;
      case "update_profile":
        navigate("/profile", { state: { aiDraft: handoff } });
        break;
    }
  };

  const closeModal = () => {
    voice.stop();
    setOpen(false);
  };

  const missCls = (field: string) => (missingSet.has(field) ? "is-missing" : "");

  return (
    <>
      <button
        type="button"
        className={`ai-neon-orb ${voice.listening ? "is-listening" : ""}`}
        onClick={() => setOpen(true)}
        aria-label="Mở trợ lý giọng nói AI"
        title="Trợ lý AI giọng nói (Tạo bản nháp & Điền sẵn form)"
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
            style={{ width: "min(690px, calc(100% - 28px))" }}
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
                    Chỉ tạo bản nháp &amp; điền sẵn form · Bạn luôn tự bấm lưu/tạo/chia sẻ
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
                    {voice.listening ? <MicOff size={18} /> : <Mic size={18} />}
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
                        ? "Ghi chú, Todo, Bình luận, Ví, Thu/Chi, Chuyển tiền, Chia sẻ, Hồ sơ"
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
                          Trường còn thiếu ({intentLabel(editableIntent)})
                        </strong>
                        <small className="muted">
                          AI không tự đoán — các ô thiếu được tô đỏ
                        </small>
                      </div>
                      {liveMissingFields.length === 0 ? (
                        <span className="ai-missing-chip is-ok">
                          Đủ thông tin — sẵn sàng mở form để bạn bấm xác nhận
                        </span>
                      ) : (
                        <div className="ai-missing-list">
                          {requiredMissing.map((item) => (
                            <div key={item.field} className="ai-missing-item">
                              <span className="ai-missing-chip is-required">
                                Thiếu bắt buộc: {item.label}
                              </span>
                              <small>{item.suggestion}</small>
                            </div>
                          ))}
                          {optionalMissing.map((item) => (
                            <div key={item.field} className="ai-missing-item">
                              <span className="ai-missing-chip is-missing">
                                Còn thiếu (đề xuất): {item.label}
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
                          style={{ width: 225 }}
                          aria-label="Chọn loại bản nháp"
                        >
                          <option value="create_note">Tạo ghi chú</option>
                          <option value="update_note">Sửa ghi chú</option>
                          <option value="share_note">Chia sẻ ghi chú</option>
                          <option value="add_comment">Bình luận ghi chú</option>
                          <option value="create_todo">Thêm công việc (Todo)</option>
                          <option value="update_todo">Sửa công việc (Todo)</option>
                          <option value="create_wallet">Tạo ví mới</option>
                          <option value="update_wallet">Chỉnh sửa ví</option>
                          <option value="share_wallet">Chia sẻ ví</option>
                          <option value="create_transaction">Thêm giao dịch thu/chi</option>
                          <option value="update_transaction">Cập nhật giao dịch</option>
                          <option value="create_transfer">Chuyển tiền liên ví</option>
                          <option value="update_profile">Cập nhật hồ sơ</option>
                          <option value="unknown">Chưa xác định</option>
                        </Select>
                      </div>

                      {(editableIntent === "create_note" || editableIntent === "update_note") && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          {editableIntent === "update_note" && (
                            <label>
                              <span className="label">Ghi chú cần sửa</span>
                              <Select
                                className={missCls("targetId")}
                                value={editableDraft.targetId ?? ""}
                                onChange={(e) => {
                                  const hit = notesContext.find((n) => n.id === e.target.value);
                                  setEditableDraft({
                                    ...editableDraft,
                                    targetType: "note",
                                    targetId: e.target.value || null,
                                    targetName: hit?.name ?? null,
                                  });
                                }}
                              >
                                <option value="">-- Chọn ghi chú --</option>
                                {notesContext.map((n) => (
                                  <option key={n.id} value={n.id}>{n.name}</option>
                                ))}
                              </Select>
                            </label>
                          )}
                          <label>
                            <span className="label">Tiêu đề</span>
                            <input
                              className={`input ${missCls("noteTitle")}`}
                              placeholder="Chưa đọc — nhập tiêu đề..."
                              value={editableDraft.noteTitle ?? ""}
                              onChange={(e) => setEditableDraft({ ...editableDraft, noteTitle: e.target.value })}
                            />
                          </label>
                          <label>
                            <span className="label">Nội dung</span>
                            <textarea
                              className={`textarea ${missCls("noteContent")}`}
                              rows={2}
                              placeholder="Chưa đọc nội dung..."
                              value={editableDraft.noteContent ?? ""}
                              onChange={(e) => setEditableDraft({ ...editableDraft, noteContent: e.target.value })}
                            />
                          </label>
                        </div>
                      )}

                      {editableIntent === "add_comment" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ghi chú</span>
                            <Select
                              className={missCls("targetId")}
                              value={editableDraft.targetId ?? ""}
                              onChange={(e) => {
                                const hit = notesContext.find((n) => n.id === e.target.value);
                                setEditableDraft({
                                  ...editableDraft,
                                  targetType: "note",
                                  targetId: e.target.value || null,
                                  targetName: hit?.name ?? null,
                                });
                              }}
                            >
                              <option value="">-- Chọn ghi chú --</option>
                              {notesContext.map((n) => (
                                <option key={n.id} value={n.id}>{n.name}</option>
                              ))}
                            </Select>
                          </label>
                          <label>
                            <span className="label">Nội dung bình luận</span>
                            <textarea
                              className={`textarea ${missCls("commentContent")}`}
                              rows={2}
                              placeholder="Nhập bình luận..."
                              value={editableDraft.commentContent ?? ""}
                              onChange={(e) => setEditableDraft({ ...editableDraft, commentContent: e.target.value })}
                            />
                          </label>
                        </div>
                      )}

                      {(editableIntent === "create_todo" || editableIntent === "update_todo") && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ghi chú gắn công việc</span>
                            <Select
                              className={missCls("targetId")}
                              value={editableDraft.targetId ?? ""}
                              onChange={(e) => {
                                const hit = notesContext.find((n) => n.id === e.target.value);
                                setEditableDraft({
                                  ...editableDraft,
                                  targetType: "note",
                                  targetId: e.target.value || null,
                                  targetName: hit?.name ?? null,
                                });
                              }}
                            >
                              <option value="">-- Chọn ghi chú --</option>
                              {notesContext.map((n) => (
                                <option key={n.id} value={n.id}>{n.name}</option>
                              ))}
                            </Select>
                          </label>
                          {editableIntent === "update_todo" && todosContext.length > 0 && (
                            <label>
                              <span className="label">Công việc cần sửa</span>
                              <Select
                                className={missCls("todoId")}
                                value={editableDraft.todoId ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({ ...editableDraft, todoId: e.target.value || null })
                                }
                              >
                                <option value="">-- Chọn công việc --</option>
                                {todosContext.map((t) => (
                                  <option key={t.id} value={t.id}>{t.title}</option>
                                ))}
                              </Select>
                            </label>
                          )}
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Tên công việc</span>
                              <input
                                className={`input ${missCls("todoTitle")}`}
                                placeholder="Nhập tên công việc..."
                                value={editableDraft.todoTitle ?? ""}
                                onChange={(e) => setEditableDraft({ ...editableDraft, todoTitle: e.target.value })}
                              />
                            </label>
                            <label>
                              <span className="label">Mức độ ưu tiên</span>
                              <Select
                                className={missCls("todoPriority")}
                                value={editableDraft.todoPriority ? String(editableDraft.todoPriority) : ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    todoPriority: e.target.value ? Number(e.target.value) : null,
                                  })
                                }
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="1">Thấp</option>
                                <option value="2">Trung bình</option>
                                <option value="3">Cao</option>
                                <option value="4">Khẩn cấp</option>
                              </Select>
                            </label>
                          </div>
                        </div>
                      )}

                      {(editableIntent === "create_wallet" || editableIntent === "update_wallet") && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          {editableIntent === "update_wallet" && (
                            <label>
                              <span className="label">Ví cần chỉnh sửa</span>
                              <Select
                                className={missCls("targetId")}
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
                                  <option key={w.id} value={w.id}>{w.name}</option>
                                ))}
                              </Select>
                            </label>
                          )}
                          <label>
                            <span className="label">Tên ví</span>
                            <input
                              className={`input ${missCls("walletName")}`}
                              placeholder="Chưa có — nhập tên ví..."
                              value={editableDraft.walletName ?? ""}
                              onChange={(e) => setEditableDraft({ ...editableDraft, walletName: e.target.value })}
                            />
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Loại ví</span>
                              <Select
                                className={missCls("walletType")}
                                value={editableDraft.walletType ?? ""}
                                onChange={(e) => setEditableDraft({ ...editableDraft, walletType: e.target.value || null })}
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="Personal">Personal</option>
                                <option value="Shared">Shared</option>
                                <option value="Cash">Cash</option>
                                <option value="Bank">Bank</option>
                              </Select>
                            </label>
                            <label>
                              <span className="label">Tiền tệ</span>
                              <Select
                                className={missCls("walletCurrency")}
                                value={editableDraft.walletCurrency ?? ""}
                                onChange={(e) => setEditableDraft({ ...editableDraft, walletCurrency: e.target.value || null })}
                              >
                                <option value="">-- AI chưa điền (chọn) --</option>
                                <option value="VND">VND</option>
                                <option value="USD">USD</option>
                                <option value="EUR">EUR</option>
                              </Select>
                            </label>
                          </div>
                          {editableIntent === "create_wallet" && (
                            <label>
                              <span className="label">Số dư ban đầu</span>
                              <input
                                className={`input ${missCls("walletInitialBalance")}`}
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
                                    walletInitialBalance: e.target.value === "" ? null : Number(e.target.value),
                                  })
                                }
                              />
                            </label>
                          )}
                        </div>
                      )}

                      {(editableIntent === "create_transaction" || editableIntent === "update_transaction") && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ví giao dịch</span>
                            <Select
                              className={missCls("targetId")}
                              value={editableDraft.targetId ?? ""}
                              onChange={(e) => {
                                const hit = walletsContext.find((w) => w.id === e.target.value);
                                setEditableDraft({
                                  ...editableDraft,
                                  targetType: "wallet",
                                  targetId: e.target.value || null,
                                  targetName: hit?.name ?? null,
                                });
                              }}
                            >
                              <option value="">-- Chọn ví --</option>
                              {walletsContext.map((w) => (
                                <option key={w.id} value={w.id}>{w.name}</option>
                              ))}
                            </Select>
                          </label>
                          {editableIntent === "update_transaction" && txContext.length > 0 && (
                            <label>
                              <span className="label">Giao dịch cần sửa</span>
                              <Select
                                className={missCls("transactionId")}
                                value={editableDraft.transactionId ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({ ...editableDraft, transactionId: e.target.value || null })
                                }
                              >
                                <option value="">-- Chọn giao dịch --</option>
                                {txContext.map((tx) => (
                                  <option key={tx.id} value={tx.id}>
                                    {tx.description || "Giao dịch"} ({tx.amount.toLocaleString("vi-VN")})
                                  </option>
                                ))}
                              </Select>
                            </label>
                          )}
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Loại giao dịch</span>
                              <Select
                                className={missCls("transactionType")}
                                value={editableDraft.transactionType ? String(editableDraft.transactionType) : ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    transactionType: e.target.value ? Number(e.target.value) : null,
                                  })
                                }
                              >
                                <option value="">-- Chọn Thu / Chi --</option>
                                <option value="1">Thu nhập</option>
                                <option value="2">Chi phí</option>
                              </Select>
                            </label>
                            <label>
                              <span className="label">Số tiền</span>
                              <input
                                className={`input ${missCls("transactionAmount")}`}
                                type="number"
                                placeholder="Nhập số tiền..."
                                value={editableDraft.transactionAmount ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    transactionAmount: e.target.value === "" ? null : Number(e.target.value),
                                  })
                                }
                              />
                            </label>
                          </div>
                          <label>
                            <span className="label">Nội dung giao dịch</span>
                            <input
                              className={`input ${missCls("transactionDescription")}`}
                              placeholder="Nhập nội dung giao dịch..."
                              value={editableDraft.transactionDescription ?? ""}
                              onChange={(e) =>
                                setEditableDraft({ ...editableDraft, transactionDescription: e.target.value })
                              }
                            />
                          </label>
                        </div>
                      )}

                      {editableIntent === "create_transfer" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Ví nguồn</span>
                              <Select
                                className={missCls("fromWalletId")}
                                value={editableDraft.fromWalletId ?? ""}
                                onChange={(e) => {
                                  const hit = walletsContext.find((w) => w.id === e.target.value);
                                  setEditableDraft({
                                    ...editableDraft,
                                    fromWalletId: e.target.value || null,
                                    fromWalletName: hit?.name ?? null,
                                    targetId: e.target.value || null,
                                  });
                                }}
                              >
                                <option value="">-- Chọn ví nguồn --</option>
                                {walletsContext.map((w) => (
                                  <option key={w.id} value={w.id}>{w.name}</option>
                                ))}
                              </Select>
                            </label>
                            <label>
                              <span className="label">Ví đích</span>
                              <Select
                                className={missCls("toWalletId")}
                                value={editableDraft.toWalletId ?? ""}
                                onChange={(e) => {
                                  const hit = walletsContext.find((w) => w.id === e.target.value);
                                  setEditableDraft({
                                    ...editableDraft,
                                    toWalletId: e.target.value || null,
                                    toWalletName: hit?.name ?? null,
                                  });
                                }}
                              >
                                <option value="">-- Chọn ví đích --</option>
                                {walletsContext.map((w) => (
                                  <option key={w.id} value={w.id}>{w.name}</option>
                                ))}
                              </Select>
                            </label>
                          </div>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Số tiền chuyển</span>
                              <input
                                className={`input ${missCls("transferAmount")}`}
                                type="number"
                                placeholder="Nhập số tiền..."
                                value={editableDraft.transferAmount ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    transferAmount: e.target.value === "" ? null : Number(e.target.value),
                                  })
                                }
                              />
                            </label>
                            <label>
                              <span className="label">Mô tả</span>
                              <input
                                className={`input ${missCls("transferDescription")}`}
                                placeholder="Tùy chọn mô tả..."
                                value={editableDraft.transferDescription ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({ ...editableDraft, transferDescription: e.target.value })
                                }
                              />
                            </label>
                          </div>
                        </div>
                      )}

                      {editableIntent === "share_note" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Ghi chú cần chia sẻ</span>
                            <Select
                              className={missCls("targetId")}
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
                                <option key={n.id} value={n.id}>{n.name}</option>
                              ))}
                            </Select>
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Username hoặc Email</span>
                              <input
                                className={`input ${missCls("shareUsernameOrEmail")}`}
                                placeholder="username hoặc email..."
                                value={editableDraft.shareUsernameOrEmail ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({ ...editableDraft, shareUsernameOrEmail: e.target.value })
                                }
                              />
                            </label>
                            <label>
                              <span className="label">Quyền truy cập</span>
                              <Select
                                className={missCls("notePermission")}
                                value={editableDraft.notePermission ? String(editableDraft.notePermission) : ""}
                                onChange={(e) =>
                                  setEditableDraft({
                                    ...editableDraft,
                                    notePermission: e.target.value ? Number(e.target.value) : null,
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
                              className={missCls("targetId")}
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
                                <option key={w.id} value={w.id}>{w.name}</option>
                              ))}
                            </Select>
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Username hoặc Email</span>
                              <input
                                className={`input ${missCls("shareUsernameOrEmail")}`}
                                placeholder="username hoặc email..."
                                value={editableDraft.shareUsernameOrEmail ?? ""}
                                onChange={(e) =>
                                  setEditableDraft({ ...editableDraft, shareUsernameOrEmail: e.target.value })
                                }
                              />
                            </label>
                            <label>
                              <span className="label">Vai trò thành viên</span>
                              <Select
                                className={missCls("walletRole")}
                                value={editableDraft.walletRole ? String(editableDraft.walletRole) : ""}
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

                      {editableIntent === "update_profile" && (
                        <div className="form-grid" style={{ marginTop: 10 }}>
                          <label>
                            <span className="label">Họ và tên</span>
                            <input
                              className={`input ${missCls("profileFullName")}`}
                              placeholder="Chưa đổi — nhập họ tên..."
                              value={editableDraft.profileFullName ?? ""}
                              onChange={(e) => setEditableDraft({ ...editableDraft, profileFullName: e.target.value })}
                            />
                          </label>
                          <div className="grid two-grid">
                            <label>
                              <span className="label">Địa chỉ</span>
                              <input
                                className={`input ${missCls("profileAddress")}`}
                                placeholder="Chưa đổi — nhập địa chỉ..."
                                value={editableDraft.profileAddress ?? ""}
                                onChange={(e) => setEditableDraft({ ...editableDraft, profileAddress: e.target.value })}
                              />
                            </label>
                            <label>
                              <span className="label">Ngày sinh</span>
                              <input
                                className={`input ${missCls("profileDateOfBirth")}`}
                                type="date"
                                value={editableDraft.profileDateOfBirth ?? ""}
                                onChange={(e) => setEditableDraft({ ...editableDraft, profileDateOfBirth: e.target.value })}
                              />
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
                        {(editableIntent === "create_note" || editableIntent === "update_note") && <FileText size={15} />}
                        {(editableIntent === "create_todo" || editableIntent === "update_todo") && <CheckSquare size={15} />}
                        {editableIntent === "add_comment" && <MessageCircle size={15} />}
                        {(editableIntent === "create_wallet" ||
                          editableIntent === "update_wallet" ||
                          editableIntent === "create_transaction" ||
                          editableIntent === "update_transaction" ||
                          editableIntent === "create_transfer") && <WalletIcon size={15} />}
                        {(editableIntent === "share_note" || editableIntent === "share_wallet") && <Share2 size={15} />}
                        {editableIntent === "update_profile" && <UserIcon size={15} />}
                        <span>
                          {editableIntent === "unknown"
                            ? "Chưa thể mở form"
                            : `Mở form ${intentLabel(editableIntent)}`}
                        </span>
                        <ArrowRight size={15} />
                      </Button>
                    </div>
                  </div>
                )}
              </div>
            ) : (
              <div className="ai-agent-body">
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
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
