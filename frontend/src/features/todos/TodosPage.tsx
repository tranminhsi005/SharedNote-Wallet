import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { CalendarDays, Check, ChevronLeft, ChevronRight, Plus, Trash2 } from "lucide-react";
import { api } from "../../lib/apiClient";
import { extractApiError } from "../../lib/format";
import type { Note, Todo } from "../../lib/types";
import {
  Button,
  Card,
  Empty,
  ErrorBox,
  Loading,
  PageHeader,
} from "../../components/ui";
import { VoiceEvidenceBanner, focusFirstMissingField } from "../ai-agent/VoiceEvidenceBanner";
import type { AiDraftHandoffState, VoiceDraftMissingField } from "../ai-agent/types";

const localDateKey = (date: Date) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;

const todoDateKey = (value: string) => {
  const date = new Date(value);
  return localDateKey(date);
};

export function TodosPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const [aiChecked, setAiChecked] = useState(false);
  const notes = useQuery<Note[]>({
    queryKey: ["notes", "todo-source"],
    queryFn: async () => {
      const r = await api.get<any>("/notes", {
        params: { page: 1, pageSize: 100 },
      });
      const raw = r.data;
      return raw.items ?? raw.data ?? [];
    },
  });
  const [noteId, setNoteId] = useState("");
  const [title, setTitle] = useState("");
  const [priority, setPriority] = useState("2");
  const [bulkRows, setBulkRows] = useState<Array<{ title: string; priority: string }>>([]);
  const [bulkError, setBulkError] = useState("");

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft) return;
    if (aiDraft.intent === "open_todo") {
      setCalendarSearch(aiDraft.draft.searchQuery ?? aiDraft.draft.todoTitle ?? "");
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }
    if (aiDraft.intent !== "create_todo") return;
    const draftItems = aiDraft.draft.todoItems;
    if (draftItems && draftItems.length > 1) {
      setNoteId(aiDraft.draft.targetId ?? "");
      setTitle("");
      setBulkRows(
        draftItems.map((item) => ({
          title: item.title ?? "",
          priority: item.priority ? String(item.priority) : "",
        })),
      );
      setBulkError("");
      setAiEvidence(aiDraft);
      setAiChecked(false);
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }
    setBulkRows([]);
    setNoteId(aiDraft.draft.targetId ?? "");
    setTitle(aiDraft.draft.todoTitle ?? "");
    setPriority(aiDraft.draft.todoPriority ? String(aiDraft.draft.todoPriority) : "");
    setAiEvidence(aiDraft);
    setAiChecked(false);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  const missingFields = useMemo<VoiceDraftMissingField[]>(() => {
    if (!aiEvidence) return [];
    const items: VoiceDraftMissingField[] = [];
    if (!noteId) items.push({ field: "targetId", label: "Ghi chú đích", required: true, suggestion: "Chọn ghi chú chứa công việc" });
    if (bulkRows.length > 0) {
      if (bulkRows.some((r) => !r.title.trim())) {
        items.push({ field: "todoTitle", label: "Tên công việc còn trống", required: true, suggestion: "Điền tên cho từng dòng công việc" });
      }
      if (bulkRows.some((r) => !r.priority)) {
        items.push({ field: "todoPriority", label: "Độ ưu tiên chưa chọn", required: true, suggestion: "Chọn mức độ ưu tiên cho từng công việc" });
      }
      return items;
    }
    if (!title.trim()) items.push({ field: "todoTitle", label: "Tên công việc", required: true, suggestion: "Nhập tên công việc cần làm" });
    if (!priority) items.push({ field: "todoPriority", label: "Độ ưu tiên", required: true, suggestion: "Chọn mức độ ưu tiên cho công việc" });
    return items;
  }, [aiEvidence, bulkRows, noteId, priority, title]);
  const [calendarMonth, setCalendarMonth] = useState(() => new Date());
  const [calendarSearch, setCalendarSearch] = useState("");
  const [status, setStatus] = useState("");
  const [calendarPriority, setCalendarPriority] = useState("");
  const [sortBy, setSortBy] = useState("dueDate");
  const [sortDirection, setSortDirection] = useState("asc");
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const monthStart = new Date(calendarMonth.getFullYear(), calendarMonth.getMonth(), 1);
  const monthEnd = new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 0, 23, 59, 59);
  const calendar = useQuery<Todo[]>({
    queryKey: ["todos", "calendar", calendarMonth.toISOString().slice(0, 7), calendarSearch, status, calendarPriority, sortBy, sortDirection],
    queryFn: async () => {
      const r = await api.get<any>("/todos/calendar", { params: {
        fromDate: `${localDateKey(monthStart)}T00:00:00`, toDate: `${localDateKey(monthEnd)}T23:59:59`,
        search: calendarSearch || undefined,
        isCompleted: status === "" ? undefined : status === "done",
        isOverdue: status === "overdue" ? true : undefined,
        priority: calendarPriority || undefined, sortBy, sortDirection,
      }});
      return r.data?.data ?? [];
    },
    retry: false,
  });
  const calendarDays = useMemo(() => {
    const firstDay = monthStart.getDay();
    const days = new Date(monthEnd).getDate();
    return Array.from({ length: Math.ceil((firstDay + days) / 7) * 7 }, (_, i) => {
      const day = i - firstDay + 1;
      return day < 1 || day > days ? null : new Date(calendarMonth.getFullYear(), calendarMonth.getMonth(), day);
    });
  }, [calendarMonth]);
  const todos = useQuery<Todo[]>({
    queryKey: ["todos", noteId],
    queryFn: async () => {
      const r = await api.get<any>(`/notes/${noteId}/todos`);
      return Array.isArray(r.data) ? r.data : r.data.data ?? [];
    },
    enabled: !!noteId,
  });
  const add = useMutation({
    mutationFn: () =>
      api.post(`/notes/${noteId}/todos`, {
        title,
        priority: Number(priority),
        position: todos.data?.length || 0,
        dueDate: null,
      }),
    onSuccess: () => {
      setTitle("");
      setAiEvidence(null);
      qc.invalidateQueries({ queryKey: ["todos", noteId] });
      qc.invalidateQueries({ queryKey: ["todos", "calendar"] });
    },
  });
  const addBulk = useMutation({
    mutationFn: async () => {
      const basePos = todos.data?.length || 0;
      for (let i = 0; i < bulkRows.length; i += 1) {
        const row = bulkRows[i];
        await api.post(`/notes/${noteId}/todos`, {
          title: row.title.trim(),
          priority: Number(row.priority),
          position: basePos + i,
          dueDate: null,
        });
      }
    },
    onSuccess: () => {
      setBulkRows([]);
      setAiEvidence(null);
      setAiChecked(false);
      setBulkError("");
      qc.invalidateQueries({ queryKey: ["todos", noteId] });
      qc.invalidateQueries({ queryKey: ["todos", "calendar"] });
    },
    onError: (err) => {
      setBulkError(extractApiError(err, "Không thể thêm danh sách công việc."));
    },
  });
  const selectedDayTodos = useMemo(
    () =>
      selectedDate
        ? (calendar.data ?? []).filter((t) => t.dueDate && todoDateKey(t.dueDate) === selectedDate)
        : [],
    [calendar.data, selectedDate],
  );
  const selectedDayNotes = useMemo(
    () =>
      selectedDate
        ? (notes.data ?? []).filter((n) => n.expiresAt && todoDateKey(n.expiresAt) === selectedDate)
        : [],
    [notes.data, selectedDate],
  );
  const toggle = async (t: Todo) => {
    await api.patch(
      `/todos/${t.id}/${t.isCompleted ? "uncomplete" : "complete"}`,
    );
    qc.invalidateQueries({ queryKey: ["todos", noteId] });
  };
  return (
    <div className="content">
      <PageHeader eyebrow="Tiến độ công việc" title="Công việc" />
      <Card id="ai-todos-card" className="todo-calendar-card" style={{ marginBottom: 16 }}>
        <VoiceEvidenceBanner
          handoff={aiEvidence}
          liveMissing={missingFields}
          checked={aiChecked}
          onCheckMissing={() => {
            setAiChecked(true);
            focusFirstMissingField("#ai-todos-card");
          }}
          onDismiss={() => {
            setAiEvidence(null);
            setAiChecked(false);
          }}
        />
        <div
          className="form-grid"
          style={{ gridTemplateColumns: "2fr 1fr auto" }}
        >
          <label>
            <span className="label">Chọn ghi chú</span>
            <select
              className={`select ${aiChecked && !noteId ? "is-missing" : ""}`}
              value={noteId}
              onChange={(e) => setNoteId(e.target.value)}
              disabled={notes.isLoading || notes.isError}
            >
              <option value="">
                {notes.isLoading
                  ? "Đang tải ghi chú..."
                  : notes.isError
                    ? "Không thể tải ghi chú"
                    : notes.data?.length
                      ? "Chọn ghi chú để xem công việc"
                      : "Chưa có ghi chú"}
              </option>
              {notes.data?.map((n) => (
                <option value={n.id} key={n.id}>
                  {n.title}
                </option>
              ))}
            </select>
          </label>
          {bulkRows.length === 0 && (
            <>
              <label>
                <span className="label">Độ ưu tiên</span>
                <select
                  className={`select ${aiChecked && !priority ? "is-missing" : ""}`}
                  value={priority}
                  onChange={(e) => setPriority(e.target.value)}
                >
                  <option value="" disabled>-- Chọn ưu tiên --</option>
                  <option value="1">Thấp</option>
                  <option value="2">Trung bình</option>
                  <option value="3">Cao</option>
                  <option value="4">Khẩn cấp</option>
                </select>
              </label>
              <Button
                style={{ alignSelf: "end" }}
                disabled={!noteId || !title.trim() || !priority || add.isPending}
                onClick={() => add.mutate()}
              >
                <Plus size={16} /> Thêm
              </Button>
            </>
          )}
        </div>
        {bulkRows.length > 0 ? (
          <div style={{ marginTop: 16 }}>
            <div className="ai-bulk-todo-list">
              {bulkRows.map((row, index) => (
                <div className="ai-bulk-todo-row ai-bulk-todo-row-compact" key={index}>
                  <span className="badge">#{index + 1}</span>
                  <input
                    className={`input ${aiChecked && !row.title.trim() ? "is-missing" : ""}`}
                    placeholder="Tên công việc..."
                    value={row.title}
                    onChange={(e) =>
                      setBulkRows((prev) =>
                        prev.map((item, idx) => (idx === index ? { ...item, title: e.target.value } : item)),
                      )
                    }
                  />
                  <select
                    className={`select ${aiChecked && !row.priority ? "is-missing" : ""}`}
                    value={row.priority}
                    onChange={(e) =>
                      setBulkRows((prev) =>
                        prev.map((item, idx) => (idx === index ? { ...item, priority: e.target.value } : item)),
                      )
                    }
                  >
                    <option value="" disabled>-- Ưu tiên --</option>
                    <option value="1">Thấp</option>
                    <option value="2">Trung bình</option>
                    <option value="3">Cao</option>
                    <option value="4">Khẩn cấp</option>
                  </select>
                  <button
                    type="button"
                    className="icon-btn"
                    disabled={bulkRows.length <= 1}
                    onClick={() => setBulkRows((prev) => prev.filter((_, idx) => idx !== index))}
                    aria-label="Xóa dòng"
                  >
                    <Trash2 size={15} />
                  </button>
                </div>
              ))}
            </div>
            {bulkError && <div className="inline-error" style={{ marginTop: 10 }}>{bulkError}</div>}
            <div className="form-actions" style={{ justifyContent: "space-between", marginTop: 12 }}>
              <Button
                variant="ghost"
                type="button"
                onClick={() => setBulkRows((prev) => [...prev, { title: "", priority: "" }])}
              >
                <Plus size={15} /> Thêm dòng
              </Button>
              <div style={{ display: "flex", gap: 10 }}>
                <Button
                  variant="ghost"
                  type="button"
                  onClick={() => {
                    setBulkRows([]);
                    setBulkError("");
                    setAiEvidence(null);
                    setAiChecked(false);
                  }}
                >
                  Hủy nháp
                </Button>
                <Button
                  disabled={
                    !noteId ||
                    addBulk.isPending ||
                    bulkRows.some((r) => !r.title.trim() || !r.priority)
                  }
                  onClick={() => addBulk.mutate()}
                >
                  <Plus size={16} /> {addBulk.isPending ? "Đang thêm..." : `Thêm tất cả (${bulkRows.length})`}
                </Button>
              </div>
            </div>
          </div>
        ) : (
          <input
            className={`input ${aiChecked && !title.trim() ? "is-missing" : ""}`}
            style={{ marginTop: 16 }}
            placeholder="Viết công việc mới..."
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
        )}
        {add.isError && (
          <div className="inline-error" style={{ marginTop: 10 }}>
            {extractApiError(add.error, "Không thể thêm công việc.")}
          </div>
        )}
      </Card>
      <Card style={{ marginBottom: 16 }}>
        <div className="section-heading" style={{ justifyContent: "space-between" }}>
          <h2><CalendarDays size={19} /> Lịch công việc</h2>
          <div className="inline-actions">
            <button className="icon-btn" onClick={() => setCalendarMonth(new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() - 1, 1))}><ChevronLeft size={16} /></button><strong>{calendarMonth.toLocaleDateString("vi-VN", { month: "long", year: "numeric" })}</strong><button className="icon-btn" onClick={() => setCalendarMonth(new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 1))}><ChevronRight size={16} /></button>
          </div>
        </div>
        <div className="form-grid" style={{ gridTemplateColumns: "2fr 1fr 1fr 1fr 1fr", marginBottom: 16 }}>
          <input className="input" placeholder="Tìm theo tên công việc..." value={calendarSearch} onChange={e => setCalendarSearch(e.target.value)} />
          <select className="select" value={status} onChange={e => setStatus(e.target.value)}><option value="">Mọi trạng thái</option><option value="done">Đã hoàn thành</option><option value="overdue">Quá hạn</option><option value="open">Chưa hoàn thành</option></select>
          <select className="select" value={calendarPriority} onChange={e => setCalendarPriority(e.target.value)}><option value="">Mọi ưu tiên</option><option value="1">Thấp</option><option value="2">Trung bình</option><option value="3">Cao</option><option value="4">Khẩn cấp</option></select>
          <select className="select" value={sortBy} onChange={e => setSortBy(e.target.value)}><option value="dueDate">Sắp xếp hạn</option><option value="createdAt">Sắp xếp ngày tạo</option></select>
          <select className="select" value={sortDirection} onChange={e => setSortDirection(e.target.value)}><option value="asc">Tăng dần</option><option value="desc">Giảm dần</option></select>
        </div>
        <div className="calendar-grid calendar-weekdays">{["CN", "T2", "T3", "T4", "T5", "T6", "T7"].map(d => <span key={d}>{d}</span>)}</div>
        <div className="calendar-grid">
          {calendarDays.map((date, i) => {
            const dayKey = date ? localDateKey(date) : null;
            const dayTodos = dayKey ? (calendar.data ?? []).filter(t => t.dueDate && todoDateKey(t.dueDate) === dayKey) : [];
            const dayNotes = dayKey ? (notes.data ?? []).filter(n => n.expiresAt && todoDateKey(n.expiresAt) === dayKey) : [];
            return <div className={`calendar-cell ${dayKey === localDateKey(new Date()) ? "today" : ""} ${dayKey && dayKey === selectedDate ? "selected" : ""}`} key={i} onClick={() => dayKey && setSelectedDate(dayKey)}>
              {date && <><span className="calendar-date">{date.getDate()}</span>{dayNotes.map(n => <div className="calendar-todo" key={`note-${n.id}`} title={n.title}>Ghi chú: {n.title}<small>{new Date(n.expiresAt!).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}</small></div>)}{dayTodos.map(t => <div className={`calendar-todo ${t.isCompleted ? "completed" : t.isOverdue ? "overdue" : ""}`} key={t.id} title={t.noteTitle}>{t.title}<small>{new Date(t.dueDate!).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}</small></div>)}</>}
            </div>;
          })}
        </div>
        {selectedDate && <div className="selected-calendar-day"><strong>Công việc & ghi chú ngày {new Date(`${selectedDate}T00:00:00`).toLocaleDateString("vi-VN")}</strong>{selectedDayNotes.map(n => <Link className="list-row" key={`selected-note-${n.id}`} to={`/notes/${n.id}`} style={{ textDecoration: "none", color: "inherit" }}><span className="grow"><strong>Ghi chú: {n.title}</strong><small className="muted">Hết hạn lúc {n.expiresAt && new Date(n.expiresAt).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}</small></span><span className="badge badge-accent">Ghi chú</span></Link>)}{selectedDayTodos.map(t => <div className={`list-row ${t.isCompleted ? "muted" : t.isOverdue ? "danger" : ""}`} key={`selected-${t.id}`}><span className="grow"><strong>{t.title}</strong><small className="muted">{t.noteTitle} · {t.dueDate && new Date(t.dueDate).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}</small></span><span className="badge">{t.isCompleted ? "Đã xong" : t.isOverdue ? "Quá hạn" : `P${t.priority}`}</span></div>)}{selectedDayNotes.length === 0 && selectedDayTodos.length === 0 && <p className="muted">Không có công việc hoặc ghi chú nào trong ngày này.</p>}</div>}
      </Card>
      {notes.isError && <div style={{ marginBottom: 16 }}><ErrorBox onRetry={() => notes.refetch()} /></div>}
      <Card>
        {!noteId ? (
          <Empty title="Chọn một ghi chú">
            Todo được gắn với từng ghi chú trong backend.
          </Empty>
        ) : todos.isLoading ? (
          <Loading />
        ) : todos.isError ? (
          <ErrorBox onRetry={() => todos.refetch()} />
        ) : todos.data?.length ? (
          <div className="list">
            {todos.data.map((t) => (
              <div className="list-row" key={t.id}>
                <button
                  className={`icon-btn ${t.isCompleted ? "badge-accent" : ""}`}
                  onClick={() => toggle(t)}
                >
                  <Check size={16} />
                </button>
                <span
                  className={`grow ${t.isCompleted ? "muted" : ""}`}
                  style={{
                    textDecoration: t.isCompleted ? "line-through" : "none",
                  }}
                >
                  {t.title}
                </span>
                {t.isOverdue && (
                  <span className="badge badge-danger">Quá hạn</span>
                )}
                <span className="badge">P{t.priority}</span>
                <button
                  className="icon-btn"
                  onClick={async () => {
                    await api.delete(`/todos/${t.id}`);
                    qc.invalidateQueries({ queryKey: ["todos", noteId] });
                  }}
                >
                  <Trash2 size={15} />
                </button>
              </div>
            ))}
          </div>
        ) : (
          <Empty title="Chưa có công việc" />
        )}
      </Card>
    </div>
  );
}
