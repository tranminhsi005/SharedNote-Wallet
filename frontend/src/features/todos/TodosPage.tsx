import { type FormEvent, useEffect, useMemo, useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useLocation, useNavigate } from "react-router-dom";
import {
  CalendarDays,
  Check,
  ChevronLeft,
  ChevronRight,
  FileText,
  Pencil,
  Plus,
  Trash2,
  X,
} from "lucide-react";
import { api } from "../../lib/apiClient";
import { date as formatDateTime, extractApiError, priorityLabel } from "../../lib/format";
import type { Note, Todo } from "../../lib/types";
import {
  Button,
  Card,
  Empty,
  ErrorBox,
  Loading,
  Modal,
  PageHeader,
  Pagination,
} from "../../components/ui";
import { VoiceEvidenceBanner, focusFirstMissingField } from "../ai-agent/VoiceEvidenceBanner";
import type { AiDraftHandoffState, VoiceDraftMissingField } from "../ai-agent/types";

const TODOS_PAGE_SIZE = 8;

const localDateKey = (d: Date) =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;

const localMonthKey = (d: Date) =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;

const todoDateKey = (value: string) => localDateKey(new Date(value));

function toLocalDateTimeInput(iso?: string | null): string {
  if (!iso) return "";
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) return "";
  const y = parsed.getFullYear();
  const m = String(parsed.getMonth() + 1).padStart(2, "0");
  const d = String(parsed.getDate()).padStart(2, "0");
  const hh = String(parsed.getHours()).padStart(2, "0");
  const mm = String(parsed.getMinutes()).padStart(2, "0");
  return `${y}-${m}-${d}T${hh}:${mm}`;
}

function fromLocalDateTimeInput(localVal: string): string | null {
  if (!localVal.trim()) return null;
  const parsed = new Date(localVal);
  if (Number.isNaN(parsed.getTime())) return null;
  return parsed.toISOString();
}

function buildTodoQueryParams({
  fromDate,
  toDate,
  search,
  status,
  priority,
  sortBy,
  sortDirection,
}: {
  fromDate?: string;
  toDate?: string;
  search: string;
  status: string;
  priority: string;
  sortBy: string;
  sortDirection: string;
}) {
  return {
    fromDate,
    toDate,
    search: search || undefined,
    isCompleted: status === "" ? undefined : status === "done",
    isOverdue: status === "overdue" ? true : undefined,
    priority: priority || undefined,
    sortBy,
    sortDirection,
  };
}

function TodoRowItem({
  todo,
  noteLabel,
  editable,
  variant,
  highlighted,
  togglePending,
  deletePending,
  onToggle,
  onEdit,
  onDelete,
}: {
  todo: Todo;
  noteLabel: string;
  editable: boolean;
  variant: "selectedDay" | "list";
  highlighted?: boolean;
  togglePending: boolean;
  deletePending: boolean;
  onToggle: (todo: Todo) => void;
  onEdit: (todo: Todo) => void;
  onDelete: (todo: Todo) => void;
}) {
  const isSelectedDay = variant === "selectedDay";
  const rowId = isSelectedDay ? undefined : `todo-row-${todo.id}`;
  const rowClassName = !isSelectedDay && highlighted ? "list-row ai-found-highlight" : "list-row";
  const editLabel = isSelectedDay ? "Sửa công việc" : "Chỉnh sửa công việc";
  const timeText = todo.dueDate
    ? new Date(todo.dueDate).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })
    : "";

  return (
    <div id={rowId} className={rowClassName}>
      <button
        type="button"
        className={`icon-btn ${todo.isCompleted ? "badge-accent" : ""}`}
        disabled={!editable || togglePending}
        onClick={() => onToggle(todo)}
        title={isSelectedDay ? undefined : todo.isCompleted ? "Đánh dấu chưa xong" : "Đánh dấu hoàn thành"}
        aria-label="Đánh dấu hoàn thành"
      >
        <Check size={16} />
      </button>
      {isSelectedDay ? (
        <span
          className="grow"
          style={{
            textDecoration: todo.isCompleted ? "line-through" : "none",
            opacity: todo.isCompleted ? 0.65 : 1,
          }}
        >
          <strong>{todo.title}</strong>
          <small className="muted" style={{ display: "block" }}>
            <Link to={`/notes/${todo.noteId}`} className="todo-note-chip" style={{ marginRight: 6 }}>
              <FileText size={11} />
              {noteLabel}
            </Link>
            {priorityLabel(todo.priority)}
            {timeText ? ` · ${timeText}` : ""}
          </small>
        </span>
      ) : (
        <div
          className={`grow ${todo.isCompleted ? "muted" : ""}`}
          style={{ opacity: todo.isCompleted ? 0.65 : 1 }}
        >
          <strong
            style={{
              display: "block",
              textDecoration: todo.isCompleted ? "line-through" : "none",
            }}
          >
            {todo.title}
          </strong>
          <div style={{ display: "flex", alignItems: "center", gap: 8, flexWrap: "wrap", marginTop: 4 }}>
            <Link to={`/notes/${todo.noteId}`} className="todo-note-chip">
              <FileText size={11} /> {noteLabel}
            </Link>
            <small className="muted">
              {priorityLabel(todo.priority)}
              {todo.dueDate ? ` · Hạn ${formatDateTime(todo.dueDate)}` : " · Chưa đặt hạn"}
            </small>
          </div>
        </div>
      )}
      {todo.isOverdue && !todo.isCompleted && (
        <span className="badge badge-danger">Quá hạn</span>
      )}
      <span className={!isSelectedDay && !todo.isCompleted && todo.priority >= 3 ? "badge badge-danger" : "badge"}>
        P{todo.priority}
      </span>
      {editable && (
        <button
          type="button"
          className="icon-btn"
          onClick={() => onEdit(todo)}
          title={isSelectedDay ? undefined : "Chỉnh sửa công việc"}
          aria-label={editLabel}
        >
          <Pencil size={14} />
        </button>
      )}
      {editable && (
        <button
          type="button"
          className="icon-btn"
          disabled={deletePending}
          onClick={() => onDelete(todo)}
          title={isSelectedDay ? undefined : "Xóa công việc"}
          aria-label="Xóa công việc"
        >
          <Trash2 size={15} />
        </button>
      )}
    </div>
  );
}

function resolveMutationError(err: unknown, fallback: string): string {
  if (err && typeof err === "object" && "response" in err) {
    return extractApiError(err, fallback);
  }
  if (err instanceof Error && err.message) {
    return err.message;
  }
  return extractApiError(err, fallback);
}

export function TodosPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const titleInputRef = useRef<HTMLInputElement | null>(null);

  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const [aiChecked, setAiChecked] = useState(false);
  const [pendingUpdateDraft, setPendingUpdateDraft] = useState<AiDraftHandoffState | null>(null);
  const [highlightedTodoIds, setHighlightedTodoIds] = useState<string[]>([]);
  const [toggleHint, setToggleHint] = useState<string | null>(null);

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

  const editableNotes = useMemo(
    () => (notes.data ?? []).filter((n) => n.canEdit !== false),
    [notes.data],
  );

  const noteById = useMemo(() => {
    const map = new Map<string, Note>();
    (notes.data ?? []).forEach((n) => map.set(n.id, n));
    return map;
  }, [notes.data]);

  // Create form state
  const [noteId, setNoteId] = useState("");
  const [title, setTitle] = useState("");
  const [priority, setPriority] = useState("2");
  const [dueDate, setDueDate] = useState("");
  const [createError, setCreateError] = useState("");
  const [bulkRows, setBulkRows] = useState<Array<{ title: string; priority: string; dueDate: string }>>([]);
  const [bulkError, setBulkError] = useState("");

  // Calendar & list filters
  const [calendarMonth, setCalendarMonth] = useState(() => new Date());
  const [calendarSearch, setCalendarSearch] = useState("");
  const [status, setStatus] = useState("");
  const [calendarPriority, setCalendarPriority] = useState("");
  const [sortBy, setSortBy] = useState("dueDate");
  const [sortDirection, setSortDirection] = useState("asc");
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const [listNoteFilter, setListNoteFilter] = useState<string>("");
  const [todoPage, setTodoPage] = useState<number>(1);
  const [actionError, setActionError] = useState("");

  // Edit modal state
  const [editTodo, setEditTodo] = useState<Todo | null>(null);
  const [editForm, setEditForm] = useState({ title: "", priority: "2", dueDate: "" });
  const [editError, setEditError] = useState("");
  const [editEvidence, setEditEvidence] = useState<AiDraftHandoffState | null>(null);
  const [editChecked, setEditChecked] = useState(false);

  // Auto-select first editable note for smooth manual creation (never overrides an AI draft needing selection)
  useEffect(() => {
    if (!noteId && !aiEvidence && editableNotes.length > 0) {
      setNoteId(editableNotes[0].id);
    }
  }, [aiEvidence, editableNotes, noteId]);

  const selectedCreateNote = noteId ? noteById.get(noteId) : undefined;

  useEffect(() => {
    if (selectedCreateNote?.hasRecurringReminder && dueDate) {
      setDueDate("");
    }
  }, [dueDate, selectedCreateNote?.hasRecurringReminder]);

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft) return;

    const normalizeStatus = (raw?: string | null): "" | "open" | "done" | "overdue" | "all" | undefined => {
      if (raw === undefined || raw === null) return undefined;
      const val = raw.trim().toLowerCase();
      if (val === "all" || val === "") return "all";
      if (val === "done" || val === "completed") return "done";
      if (val === "open" || val === "pending" || val === "incomplete") return "open";
      if (val === "overdue") return "overdue";
      return undefined;
    };

    const applyTodoFilters = (draft: AiDraftHandoffState["draft"]) => {
      const normalizedStatus = normalizeStatus(draft.todoFilterStatus);
      const hasPriority = draft.todoFilterPriority !== undefined && draft.todoFilterPriority !== null;
      const hasSearch = draft.searchQuery !== undefined && draft.searchQuery !== null;
      const hasNote = Boolean(draft.targetId);
      const hasFilterCriteria = normalizedStatus !== undefined || hasPriority || hasSearch || hasNote;

      if (hasFilterCriteria) {
        setStatus(normalizedStatus && normalizedStatus !== "all" ? normalizedStatus : "");
        setCalendarPriority(
          draft.todoFilterPriority && draft.todoFilterPriority >= 1 && draft.todoFilterPriority <= 4
            ? String(draft.todoFilterPriority)
            : "",
        );
        setCalendarSearch(draft.searchQuery ?? "");
        setListNoteFilter(draft.targetId ?? "");
      }

      if (draft.todoSortBy === "dueDate" || draft.todoSortBy === "createdAt") setSortBy(draft.todoSortBy);
      if (draft.todoSortDirection === "asc" || draft.todoSortDirection === "desc") {
        setSortDirection(draft.todoSortDirection);
      }
      setSelectedDate(null);
      setTodoPage(1);
      window.setTimeout(() => {
        document.getElementById("todo-filter-section")?.scrollIntoView({ behavior: "smooth", block: "center" });
      }, 160);
    };

    if (aiDraft.intent === "filter_todos") {
      applyTodoFilters(aiDraft.draft);
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }

    if (aiDraft.intent === "open_todo") {
      const hasFilterFields =
        aiDraft.draft.todoFilterStatus !== undefined && aiDraft.draft.todoFilterStatus !== null ||
        aiDraft.draft.todoFilterPriority !== undefined && aiDraft.draft.todoFilterPriority !== null ||
        Boolean(aiDraft.draft.todoSortBy) ||
        Boolean(aiDraft.draft.todoSortDirection);

      if (hasFilterFields) {
        applyTodoFilters(aiDraft.draft);
      } else {
        setCalendarSearch(aiDraft.draft.searchQuery ?? aiDraft.draft.todoTitle ?? "");
      }
      if (aiDraft.draft.todoId) {
        setHighlightedTodoIds([aiDraft.draft.todoId]);
      }
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }

    if (aiDraft.intent === "update_todo" || aiDraft.intent === "toggle_todo") {
      setPendingUpdateDraft(aiDraft);
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }

    if (aiDraft.intent !== "create_todo") return;

    setCreateError("");
    const draftItems = aiDraft.draft.todoItems;
    if (draftItems && draftItems.length > 1) {
      setNoteId(aiDraft.draft.targetId ?? "");
      setTitle("");
      setDueDate("");
      setBulkRows(
        draftItems.map((item) => ({
          title: item.title ?? "",
          priority: item.priority ? String(item.priority) : "",
          dueDate: toLocalDateTimeInput(item.dueDate),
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
    setDueDate(toLocalDateTimeInput(aiDraft.draft.todoDueDate));
    setAiEvidence(aiDraft);
    setAiChecked(false);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  const missingFields = useMemo<VoiceDraftMissingField[]>(() => {
    if (!aiEvidence) return [];
    const items: VoiceDraftMissingField[] = [];
    if (!noteId) {
      items.push({
        field: "targetId",
        label: "Ghi chú đích",
        required: true,
        suggestion: "Chọn ghi chú chứa công việc",
      });
    }
    if (bulkRows.length > 0) {
      if (bulkRows.some((r) => !r.title.trim())) {
        items.push({
          field: "todoTitle",
          label: "Tên công việc còn trống",
          required: true,
          suggestion: "Điền tên cho từng dòng công việc",
        });
      }
      if (bulkRows.some((r) => !r.priority)) {
        items.push({
          field: "todoPriority",
          label: "Độ ưu tiên chưa chọn",
          required: true,
          suggestion: "Chọn mức độ ưu tiên cho từng công việc",
        });
      }
      return items;
    }
    if (!title.trim()) {
      items.push({
        field: "todoTitle",
        label: "Tên công việc",
        required: true,
        suggestion: "Nhập tên công việc cần làm",
      });
    }
    if (!priority) {
      items.push({
        field: "todoPriority",
        label: "Độ ưu tiên",
        required: true,
        suggestion: "Chọn mức độ ưu tiên cho công việc",
      });
    }
    return items;
  }, [aiEvidence, bulkRows, noteId, priority, title]);

  const monthStart = useMemo(
    () => new Date(calendarMonth.getFullYear(), calendarMonth.getMonth(), 1, 0, 0, 0, 0),
    [calendarMonth],
  );
  const monthEnd = useMemo(
    () => new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 0, 23, 59, 59, 999),
    [calendarMonth],
  );

  const monthKey = localMonthKey(calendarMonth);
  const isCurrentMonth = monthKey === localMonthKey(new Date());

  // Month-scoped todos (for calendar cells)
  const calendar = useQuery<Todo[]>({
    queryKey: [
      "todos",
      "calendar",
      monthKey,
      calendarSearch,
      status,
      calendarPriority,
      sortBy,
      sortDirection,
    ],
    queryFn: async () => {
      const r = await api.get<any>("/todos/calendar", {
        params: buildTodoQueryParams({
          fromDate: monthStart.toISOString(),
          toDate: monthEnd.toISOString(),
          search: calendarSearch,
          status,
          priority: calendarPriority,
          sortBy,
          sortDirection,
        }),
      });
      return r.data?.data ?? [];
    },
    retry: false,
  });

  // All accessible todos (including todos without dueDate) for the task list below
  const allTodos = useQuery<Todo[]>({
    queryKey: [
      "todos",
      "all-list",
      calendarSearch,
      status,
      calendarPriority,
      sortBy,
      sortDirection,
    ],
    queryFn: async () => {
      const r = await api.get<any>("/todos/calendar", {
        params: buildTodoQueryParams({
          search: calendarSearch,
          status,
          priority: calendarPriority,
          sortBy,
          sortDirection,
        }),
      });
      return r.data?.data ?? [];
    },
    retry: false,
  });

  // Resolve pending update_todo / toggle_todo AI handoff once allTodos loads
  useEffect(() => {
    if (!pendingUpdateDraft || allTodos.isLoading) return;
    if (pendingUpdateDraft.intent === "toggle_todo") {
      void allTodos.refetch();
      void calendar.refetch();
      const ids =
        pendingUpdateDraft.draft.todoIds && pendingUpdateDraft.draft.todoIds.length > 0
          ? pendingUpdateDraft.draft.todoIds
          : pendingUpdateDraft.draft.todoId
            ? [pendingUpdateDraft.draft.todoId]
            : [];
      setHighlightedTodoIds(ids);
      const actionLabel =
        pendingUpdateDraft.draft.todoCompleteAction === false
          ? "bỏ đánh dấu hoàn thành"
          : "đánh dấu hoàn thành";
      setToggleHint(
        ids.length > 1
          ? `SH đã ${actionLabel} cho ${ids.length} công việc của bạn.`
          : `SH đã ${actionLabel} công việc cho bạn.`,
      );
      if (ids.length > 0) {
        window.setTimeout(() => {
          document.getElementById(`todo-row-${ids[0]}`)?.scrollIntoView({ behavior: "smooth", block: "center" });
        }, 160);
      }
      setPendingUpdateDraft(null);
      return;
    }

    const list = allTodos.data ?? [];
    const targetId = pendingUpdateDraft.draft.todoId;
    const queryTitle = (pendingUpdateDraft.draft.todoTitle ?? pendingUpdateDraft.draft.searchQuery ?? "").trim().toLowerCase();
    const matched =
      (targetId ? list.find((t) => t.id === targetId) : undefined) ??
      (queryTitle ? list.find((t) => t.title.toLowerCase().includes(queryTitle)) : undefined);

    if (matched) {
      setEditTodo(matched);
      setEditForm({
        title: pendingUpdateDraft.draft.todoTitle?.trim() ? pendingUpdateDraft.draft.todoTitle : matched.title,
        priority: pendingUpdateDraft.draft.todoPriority
          ? String(pendingUpdateDraft.draft.todoPriority)
          : String(matched.priority),
        dueDate: pendingUpdateDraft.draft.todoDueDate
          ? toLocalDateTimeInput(pendingUpdateDraft.draft.todoDueDate)
          : toLocalDateTimeInput(matched.dueDate),
      });
      setEditError("");
      setEditEvidence(pendingUpdateDraft);
      setEditChecked(false);
    }
    setPendingUpdateDraft(null);
  }, [allTodos, calendar, pendingUpdateDraft]);

  const calendarDays = useMemo(() => {
    const firstDay = monthStart.getDay();
    const days = monthEnd.getDate();
    return Array.from({ length: Math.ceil((firstDay + days) / 7) * 7 }, (_, i) => {
      const day = i - firstDay + 1;
      return day < 1 || day > days
        ? null
        : new Date(calendarMonth.getFullYear(), calendarMonth.getMonth(), day);
    });
  }, [calendarMonth, monthEnd, monthStart]);

  const invalidateTodoQueries = () => {
    qc.invalidateQueries({ queryKey: ["todos"] });
    qc.invalidateQueries({ queryKey: ["notes"] });
  };

  const validateDueDateForNote = (localDue: string, targetNote?: Note, previousIso?: string | null): string | null => {
    if (!localDue.trim()) return null;
    if (targetNote?.hasRecurringReminder) {
      return "Ghi chú định kỳ không hỗ trợ đặt hạn riêng cho từng công việc.";
    }
    const parsed = new Date(localDue);
    if (Number.isNaN(parsed.getTime())) {
      return "Định dạng ngày hạn không hợp lệ.";
    }
    const unchanged =
      previousIso && Math.abs(parsed.getTime() - new Date(previousIso).getTime()) <= 60_000;
    if (!unchanged && parsed <= new Date()) {
      return "Hạn công việc phải nằm trong tương lai.";
    }
    if (targetNote?.expiresAt && parsed > new Date(targetNote.expiresAt)) {
      return "Hạn công việc không được vượt quá hạn của ghi chú.";
    }
    return null;
  };

  const add = useMutation({
    mutationFn: async () => {
      const err = validateDueDateForNote(dueDate, selectedCreateNote);
      if (err) throw new Error(err);

      const existingForNote = (allTodos.data ?? []).filter((t) => t.noteId === noteId).length;
      return api.post(`/notes/${noteId}/todos`, {
        title: title.trim(),
        priority: Number(priority),
        position: existingForNote,
        dueDate: selectedCreateNote?.hasRecurringReminder ? null : fromLocalDateTimeInput(dueDate),
      });
    },
    onSuccess: () => {
      setTitle("");
      setDueDate("");
      setCreateError("");
      setAiEvidence(null);
      setAiChecked(false);
      invalidateTodoQueries();
    },
    onError: (err) => {
      setCreateError(resolveMutationError(err, "Không thể thêm công việc."));
    },
  });

  const addBulk = useMutation({
    mutationFn: async () => {
      for (let i = 0; i < bulkRows.length; i += 1) {
        const err = validateDueDateForNote(bulkRows[i].dueDate, selectedCreateNote);
        if (err) throw new Error(`Dòng #${i + 1}: ${err}`);
      }

      const basePos = (allTodos.data ?? []).filter((t) => t.noteId === noteId).length;
      for (let i = 0; i < bulkRows.length; i += 1) {
        const row = bulkRows[i];
        await api.post(`/notes/${noteId}/todos`, {
          title: row.title.trim(),
          priority: Number(row.priority),
          position: basePos + i,
          dueDate: selectedCreateNote?.hasRecurringReminder ? null : fromLocalDateTimeInput(row.dueDate),
        });
      }
    },
    onSuccess: () => {
      setBulkRows([]);
      setAiEvidence(null);
      setAiChecked(false);
      setBulkError("");
      invalidateTodoQueries();
    },
    onError: (err) => {
      setBulkError(resolveMutationError(err, "Không thể thêm danh sách công việc."));
    },
  });

  const toggleMutation = useMutation({
    mutationFn: (t: Todo) =>
      api.patch(`/todos/${t.id}/${t.isCompleted ? "uncomplete" : "complete"}`),
    onSuccess: () => {
      setActionError("");
      setToggleHint(null);
      invalidateTodoQueries();
    },
    onError: (err) => {
      setActionError(extractApiError(err, "Không thể cập nhật trạng thái công việc."));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/todos/${id}`),
    onSuccess: () => {
      setActionError("");
      invalidateTodoQueries();
    },
    onError: (err) => {
      setActionError(extractApiError(err, "Không thể xóa công việc này."));
    },
  });

  const updateMutation = useMutation({
    mutationFn: async () => {
      if (!editTodo) return;
      const parentNote = noteById.get(editTodo.noteId);
      const err = validateDueDateForNote(editForm.dueDate, parentNote, editTodo.dueDate);
      if (err) throw new Error(err);

      await api.put(`/todos/${editTodo.id}`, {
        title: editForm.title.trim(),
        description: editTodo.description ?? null,
        priority: Number(editForm.priority),
        dueDate: parentNote?.hasRecurringReminder ? null : fromLocalDateTimeInput(editForm.dueDate),
        position: editTodo.position ?? 0,
      });
    },
    onSuccess: () => {
      setEditTodo(null);
      setEditEvidence(null);
      setEditChecked(false);
      setEditError("");
      invalidateTodoQueries();
    },
    onError: (err) => {
      setEditError(resolveMutationError(err, "Không thể lưu thay đổi công việc."));
    },
  });

  const todosByDate = useMemo(() => {
    const map = new Map<string, Todo[]>();
    for (const todo of calendar.data ?? []) {
      if (!todo.dueDate) continue;
      const key = todoDateKey(todo.dueDate);
      const list = map.get(key);
      if (list) list.push(todo);
      else map.set(key, [todo]);
    }
    return map;
  }, [calendar.data]);

  const notesByExpiryDate = useMemo(() => {
    const map = new Map<string, Note[]>();
    for (const note of notes.data ?? []) {
      if (!note.expiresAt) continue;
      const key = todoDateKey(note.expiresAt);
      const list = map.get(key);
      if (list) list.push(note);
      else map.set(key, [note]);
    }
    return map;
  }, [notes.data]);

  const selectedDayTodos = useMemo(
    () => (selectedDate ? todosByDate.get(selectedDate) ?? [] : []),
    [selectedDate, todosByDate],
  );

  const selectedDayNotes = useMemo(
    () => (selectedDate ? notesByExpiryDate.get(selectedDate) ?? [] : []),
    [notesByExpiryDate, selectedDate],
  );

  const displayedTodos = useMemo(() => {
    const items = allTodos.data ?? [];
    if (!listNoteFilter) return items;
    return items.filter((t) => t.noteId === listNoteFilter);
  }, [allTodos.data, listNoteFilter]);

  useEffect(() => {
    setTodoPage(1);
  }, [calendarPriority, calendarSearch, listNoteFilter, sortBy, sortDirection, status]);

  const totalTodoPages = Math.max(1, Math.ceil(displayedTodos.length / TODOS_PAGE_SIZE));
  const safeTodoPage = Math.min(todoPage, totalTodoPages);

  useEffect(() => {
    if (highlightedTodoIds.length === 0 || displayedTodos.length === 0) return;
    const idx = displayedTodos.findIndex((t) => highlightedTodoIds.includes(t.id));
    if (idx >= 0) {
      setTodoPage(Math.floor(idx / TODOS_PAGE_SIZE) + 1);
    }
  }, [displayedTodos, highlightedTodoIds]);

  const pagedTodos = useMemo(
    () =>
      displayedTodos.slice(
        (safeTodoPage - 1) * TODOS_PAGE_SIZE,
        safeTodoPage * TODOS_PAGE_SIZE,
      ),
    [displayedTodos, safeTodoPage],
  );

  const canEditTodo = (t: Todo) => {
    const n = noteById.get(t.noteId);
    return n ? n.canEdit !== false : true;
  };

  const openEditDialog = (t: Todo) => {
    setEditTodo(t);
    setEditForm({
      title: t.title,
      priority: String(t.priority),
      dueDate: toLocalDateTimeInput(t.dueDate),
    });
    setEditError("");
    setEditEvidence(null);
    setEditChecked(false);
  };

  const handleDeleteTodo = (t: Todo) => {
    if (!window.confirm(`Xóa công việc "${t.title}"?`)) return;
    deleteMutation.mutate(t.id);
  };

  const prefillDateForNewTodo = (dayKey: string) => {
    const now = new Date();
    const todayKey = localDateKey(now);
    let defaultTime = "09:00";
    if (dayKey === todayKey) {
      const nextHour = Math.min(23, now.getHours() + 1);
      defaultTime = `${String(nextHour).padStart(2, "0")}:30`;
    }
    setDueDate(`${dayKey}T${defaultTime}`);
    setCreateError("");
    document.getElementById("ai-todos-card")?.scrollIntoView({ behavior: "smooth", block: "center" });
    window.setTimeout(() => titleInputRef.current?.focus(), 160);
  };

  const handleCreateSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (!noteId || !title.trim() || !priority || add.isPending) return;
    setCreateError("");
    add.mutate();
  };

  const editParentNote = editTodo ? noteById.get(editTodo.noteId) : undefined;

  return (
    <div className="content">
      <PageHeader eyebrow="Tiến độ công việc" title="Công việc" />

      <Card id="ai-todos-card" style={{ marginBottom: 16 }}>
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

        {!notes.isLoading && !notes.isError && editableNotes.length === 0 ? (
          <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12, flexWrap: "wrap" }}>
            <span className="muted">
              Mỗi công việc thuộc về một ghi chú. Bạn hãy tạo ít nhất một ghi chú trước khi thêm công việc nhé.
            </span>
            <Link to="/notes" className="btn">
              <Plus size={15} /> Tạo ghi chú mới
            </Link>
          </div>
        ) : bulkRows.length > 0 ? (
          <div>
            <label style={{ display: "block", maxWidth: 420 }}>
              <span className="label">Ghi chú đích</span>
              <select
                className={`select ${aiChecked && !noteId ? "is-missing" : ""}`}
                value={noteId}
                onChange={(e) => setNoteId(e.target.value)}
                disabled={notes.isLoading || notes.isError}
              >
                <option value="">-- Chọn ghi chú chứa danh sách công việc --</option>
                {editableNotes.map((n) => (
                  <option value={n.id} key={n.id}>
                    {n.title || "Ghi chú không tiêu đề"}
                  </option>
                ))}
              </select>
            </label>

            <div style={{ marginTop: 16 }}>
              <div className="ai-bulk-todo-list">
                {bulkRows.map((row, index) => (
                  <div className="ai-bulk-todo-row" key={index}>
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
                    <input
                      className="input"
                      type="datetime-local"
                      disabled={Boolean(selectedCreateNote?.hasRecurringReminder)}
                      value={row.dueDate}
                      onChange={(e) =>
                        setBulkRows((prev) =>
                          prev.map((item, idx) => (idx === index ? { ...item, dueDate: e.target.value } : item)),
                        )
                      }
                    />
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
              {selectedCreateNote?.hasRecurringReminder && (
                <small className="muted" style={{ display: "block", marginTop: 8 }}>
                  Ghi chú định kỳ: công việc không dùng hạn hoàn thành riêng.
                </small>
              )}
              {bulkError && <div className="inline-error" style={{ marginTop: 10 }}>{bulkError}</div>}
              <div className="form-actions" style={{ justifyContent: "space-between", marginTop: 12 }}>
                <Button
                  variant="ghost"
                  type="button"
                  onClick={() => setBulkRows((prev) => [...prev, { title: "", priority: "2", dueDate: "" }])}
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
          </div>
        ) : (
          <form onSubmit={handleCreateSubmit}>
            <div className="todo-create-grid">
              <label>
                <span className="label">Chọn ghi chú</span>
                <select
                  className={`select ${aiChecked && !noteId ? "is-missing" : ""}`}
                  value={noteId}
                  onChange={(e) => {
                    setNoteId(e.target.value);
                    setCreateError("");
                  }}
                  disabled={notes.isLoading || notes.isError}
                >
                  <option value="">
                    {notes.isLoading
                      ? "Đang tải ghi chú..."
                      : notes.isError
                        ? "Không thể tải ghi chú"
                        : "-- Chọn ghi chú --"}
                  </option>
                  {editableNotes.map((n) => (
                    <option value={n.id} key={n.id}>
                      {n.title || "Ghi chú không tiêu đề"}
                    </option>
                  ))}
                </select>
              </label>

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

              <label>
                <span className="label">Hạn hoàn thành (tùy chọn)</span>
                <input
                  className="input"
                  type="datetime-local"
                  value={dueDate}
                  disabled={Boolean(selectedCreateNote?.hasRecurringReminder)}
                  onChange={(e) => {
                    setDueDate(e.target.value);
                    setCreateError("");
                  }}
                />
              </label>

              <Button
                type="submit"
                disabled={!noteId || !title.trim() || !priority || add.isPending}
              >
                <Plus size={16} /> {add.isPending ? "Đang thêm..." : "Thêm"}
              </Button>
            </div>

            <input
              ref={titleInputRef}
              className={`input ${aiChecked && !title.trim() ? "is-missing" : ""}`}
              style={{ marginTop: 12 }}
              placeholder="Viết công việc mới rồi nhấn Enter hoặc bấm Thêm..."
              value={title}
              onChange={(e) => {
                setTitle(e.target.value);
                if (createError) setCreateError("");
              }}
            />

            {selectedCreateNote?.hasRecurringReminder && (
              <small className="muted" style={{ display: "block", marginTop: 6 }}>
                Ghi chú "{selectedCreateNote.title}" đang bật nhắc định kỳ nên công việc không dùng hạn riêng.
              </small>
            )}

            {createError && (
              <div className="inline-error" style={{ marginTop: 10 }}>
                {createError}
              </div>
            )}
          </form>
        )}
      </Card>

      <Card style={{ marginBottom: 16 }}>
        <div className="section-heading">
          <h2>
            <CalendarDays size={19} /> Lịch công việc
          </h2>
          <div className="todo-month-stepper">
            {!isCurrentMonth && (
              <button
                type="button"
                className="report-period-btn"
                onClick={() => setCalendarMonth(new Date())}
              >
                Hôm nay
              </button>
            )}
            <button
              type="button"
              className="icon-btn"
              aria-label="Tháng trước"
              onClick={() =>
                setCalendarMonth(
                  new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() - 1, 1),
                )
              }
            >
              <ChevronLeft size={16} />
            </button>
            <strong className="todo-month-label">
              {calendarMonth.toLocaleDateString("vi-VN", { month: "long", year: "numeric" })}
            </strong>
            <button
              type="button"
              className="icon-btn"
              aria-label="Tháng sau"
              onClick={() =>
                setCalendarMonth(
                  new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 1),
                )
              }
            >
              <ChevronRight size={16} />
            </button>
          </div>
        </div>

        <div id="todo-filter-section" className="todo-filter-grid">
          <input
            className="input"
            placeholder="Tìm theo tên công việc hoặc ghi chú..."
            value={calendarSearch}
            onChange={(e) => setCalendarSearch(e.target.value)}
          />
          <select className="select" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">Mọi trạng thái</option>
            <option value="open">Chưa hoàn thành</option>
            <option value="done">Đã hoàn thành</option>
            <option value="overdue">Quá hạn</option>
          </select>
          <select
            className="select"
            value={calendarPriority}
            onChange={(e) => setCalendarPriority(e.target.value)}
          >
            <option value="">Mọi ưu tiên</option>
            <option value="1">Thấp</option>
            <option value="2">Trung bình</option>
            <option value="3">Cao</option>
            <option value="4">Khẩn cấp</option>
          </select>
          <select className="select" value={sortBy} onChange={(e) => setSortBy(e.target.value)}>
            <option value="dueDate">Sắp xếp theo hạn</option>
            <option value="createdAt">Sắp xếp ngày tạo</option>
          </select>
          <select
            className="select"
            value={sortDirection}
            onChange={(e) => setSortDirection(e.target.value)}
          >
            <option value="asc">Tăng dần</option>
            <option value="desc">Giảm dần</option>
          </select>
        </div>

        {calendar.isError && (
          <div style={{ marginBottom: 12 }}>
            <ErrorBox onRetry={() => calendar.refetch()} />
          </div>
        )}

        <div className="calendar-grid calendar-weekdays">
          {["CN", "T2", "T3", "T4", "T5", "T6", "T7"].map((d) => (
            <span key={d}>{d}</span>
          ))}
        </div>
        <div className="calendar-grid">
          {calendarDays.map((dayDate, i) => {
            const dayKey = dayDate ? localDateKey(dayDate) : null;
            const dayTodos = dayKey ? todosByDate.get(dayKey) ?? [] : [];
            const dayNotes = dayKey ? notesByExpiryDate.get(dayKey) ?? [] : [];
            return (
              <div
                className={`calendar-cell ${dayKey === localDateKey(new Date()) ? "today" : ""} ${dayKey && dayKey === selectedDate ? "selected" : ""}`}
                key={i}
                onClick={() => dayKey && setSelectedDate(dayKey === selectedDate ? null : dayKey)}
              >
                {dayDate && (
                  <>
                    <span className="calendar-date">{dayDate.getDate()}</span>
                    {dayNotes.map((n) => (
                      <div className="calendar-todo" key={`note-${n.id}`} title={n.title}>
                        Ghi chú: {n.title}
                        <small>
                          {new Date(n.expiresAt!).toLocaleTimeString("vi-VN", {
                            hour: "2-digit",
                            minute: "2-digit",
                          })}
                        </small>
                      </div>
                    ))}
                    {dayTodos.map((t) => (
                      <div
                        className={`calendar-todo ${t.isCompleted ? "completed" : t.isOverdue ? "overdue" : ""}`}
                        key={t.id}
                        title={t.noteTitle ? `${t.title} (${t.noteTitle})` : t.title}
                      >
                        {t.title}
                        <small>
                          {new Date(t.dueDate!).toLocaleTimeString("vi-VN", {
                            hour: "2-digit",
                            minute: "2-digit",
                          })}
                        </small>
                      </div>
                    ))}
                  </>
                )}
              </div>
            );
          })}
        </div>

        {selectedDate && (
          <div className="selected-calendar-day">
            <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 8, flexWrap: "wrap" }}>
              <strong>
                Công việc &amp; ghi chú ngày{" "}
                {new Date(`${selectedDate}T00:00:00`).toLocaleDateString("vi-VN")}
              </strong>
              <div className="inline-actions">
                {editableNotes.length > 0 && (
                  <button
                    type="button"
                    className="report-period-btn"
                    onClick={() => prefillDateForNewTodo(selectedDate)}
                  >
                    + Thêm việc ngày này
                  </button>
                )}
                <button
                  type="button"
                  className="icon-btn"
                  aria-label="Đóng chi tiết ngày"
                  onClick={() => setSelectedDate(null)}
                >
                  <X size={15} />
                </button>
              </div>
            </div>

            {selectedDayNotes.map((n) => (
              <Link
                className="list-row"
                key={`selected-note-${n.id}`}
                to={`/notes/${n.id}`}
                style={{ textDecoration: "none", color: "inherit" }}
              >
                <span className="grow">
                  <strong>Ghi chú: {n.title}</strong>
                  <small className="muted" style={{ display: "block" }}>
                    Hết hạn lúc{" "}
                    {n.expiresAt &&
                      new Date(n.expiresAt).toLocaleTimeString("vi-VN", {
                        hour: "2-digit",
                        minute: "2-digit",
                      })}
                  </small>
                </span>
                <span className="badge badge-accent">Ghi chú</span>
              </Link>
            ))}

            {selectedDayTodos.map((t) => (
              <TodoRowItem
                key={`selected-${t.id}`}
                todo={t}
                noteLabel={t.noteTitle || noteById.get(t.noteId)?.title || "Xem ghi chú"}
                editable={canEditTodo(t)}
                variant="selectedDay"
                togglePending={toggleMutation.isPending}
                deletePending={deleteMutation.isPending}
                onToggle={(todo) => toggleMutation.mutate(todo)}
                onEdit={openEditDialog}
                onDelete={handleDeleteTodo}
              />
            ))}

            {selectedDayNotes.length === 0 && selectedDayTodos.length === 0 && (
              <p className="muted" style={{ margin: 0 }}>
                Không có công việc hoặc ghi chú nào có hạn trong ngày này.
              </p>
            )}
          </div>
        )}
      </Card>

      {notes.isError && (
        <div style={{ marginBottom: 16 }}>
          <ErrorBox onRetry={() => notes.refetch()} />
        </div>
      )}

      <Card>
        <div className="section-heading">
          <h2>
            Danh sách công việc{" "}
            {!allTodos.isLoading && (
              <span className="badge" style={{ marginLeft: 4 }}>
                {displayedTodos.length}
              </span>
            )}
          </h2>
          <div className="inline-actions">
            <select
              className="select"
              style={{ minWidth: 210 }}
              value={listNoteFilter}
              onChange={(e) => setListNoteFilter(e.target.value)}
              aria-label="Lọc danh sách theo ghi chú"
            >
              <option value="">Tất cả ghi chú</option>
              {(notes.data ?? []).map((n) => (
                <option value={n.id} key={n.id}>
                  {n.title || "Ghi chú không tiêu đề"}
                </option>
              ))}
            </select>
          </div>
        </div>

        {toggleHint && (
          <div className="ai-form-checkbar" style={{ marginBottom: 12 }}>
            <div className="ai-form-checkbar-row">
              <span className="ai-form-checkbar-status is-ready">{toggleHint}</span>
              <button
                type="button"
                className="ai-check-dismiss"
                onClick={() => {
                  setToggleHint(null);
                  setHighlightedTodoIds([]);
                }}
                aria-label="Ẩn gợi ý"
              >
                <X size={13} />
              </button>
            </div>
          </div>
        )}

        {actionError && (
          <div className="inline-error" style={{ marginBottom: 12 }}>
            {actionError}
          </div>
        )}

        {allTodos.isLoading ? (
          <Loading />
        ) : allTodos.isError ? (
          <ErrorBox onRetry={() => allTodos.refetch()} />
        ) : displayedTodos.length > 0 ? (
          <>
            <div className="list">
              {pagedTodos.map((t) => (
                <TodoRowItem
                  key={t.id}
                  todo={t}
                  noteLabel={t.noteTitle || noteById.get(t.noteId)?.title || "Ghi chú"}
                  editable={canEditTodo(t)}
                  variant="list"
                  highlighted={highlightedTodoIds.includes(t.id)}
                  togglePending={toggleMutation.isPending}
                  deletePending={deleteMutation.isPending}
                  onToggle={(todo) => toggleMutation.mutate(todo)}
                  onEdit={openEditDialog}
                  onDelete={handleDeleteTodo}
                />
              ))}
            </div>
            <Pagination
              page={safeTodoPage}
              totalPages={totalTodoPages}
              onChange={setTodoPage}
            />
          </>
        ) : (
          <Empty title="Chưa có công việc khớp bộ lọc">
            Thêm công việc mới ở khung phía trên hoặc điều chỉnh bộ lọc tìm kiếm.
          </Empty>
        )}
      </Card>

      {editTodo && (
        <Modal id="ai-todo-edit-dialog" width="min(520px, calc(100% - 32px))">
          <div className="page-header" style={{ marginBottom: 18 }}>
              <h2 className="h2">Chỉnh sửa công việc</h2>
              <button
                type="button"
                className="icon-btn"
                onClick={() => {
                  setEditTodo(null);
                  setEditEvidence(null);
                  setEditChecked(false);
                  setEditError("");
                }}
              >
                <X size={16} />
              </button>
            </div>

            <VoiceEvidenceBanner
              handoff={editEvidence}
              liveMissing={[
                ...(!editForm.title.trim()
                  ? [{ field: "todoTitle", label: "Tên công việc", required: true, suggestion: "Nhập tên công việc" }]
                  : []),
                ...(!editForm.priority
                  ? [{ field: "todoPriority", label: "Độ ưu tiên", required: true, suggestion: "Chọn mức độ ưu tiên" }]
                  : []),
              ]}
              checked={editChecked}
              onCheckMissing={() => {
                setEditChecked(true);
                focusFirstMissingField("#ai-todo-edit-dialog");
              }}
              onDismiss={() => {
                setEditEvidence(null);
                setEditChecked(false);
              }}
            />

            <form
              className="form-grid"
              onSubmit={(e) => {
                e.preventDefault();
                updateMutation.mutate();
              }}
            >
              <label>
                <span className="label">Tên công việc</span>
                <input
                  className={`input ${editChecked && !editForm.title.trim() ? "is-missing" : ""}`}
                  required
                  value={editForm.title}
                  onChange={(e) => setEditForm({ ...editForm, title: e.target.value })}
                />
              </label>
              <label>
                <span className="label">Mức độ ưu tiên</span>
                <select
                  className={`select ${editChecked && !editForm.priority ? "is-missing" : ""}`}
                  value={editForm.priority}
                  onChange={(e) => setEditForm({ ...editForm, priority: e.target.value })}
                >
                  <option value="" disabled>-- Chọn mức độ ưu tiên --</option>
                  <option value="4">Khẩn cấp</option>
                  <option value="3">Cao</option>
                  <option value="2">Trung bình</option>
                  <option value="1">Thấp</option>
                </select>
              </label>
              <label>
                <span className="label">
                  <CalendarDays size={14} /> Hạn hoàn thành (tùy chọn)
                </span>
                <input
                  className="input"
                  type="datetime-local"
                  disabled={Boolean(editParentNote?.hasRecurringReminder)}
                  value={editForm.dueDate}
                  onChange={(e) => setEditForm({ ...editForm, dueDate: e.target.value })}
                />
                {editParentNote?.hasRecurringReminder && (
                  <small className="muted">Ghi chú định kỳ: công việc không có hạn riêng.</small>
                )}
              </label>

              {editError && <div className="inline-error">{editError}</div>}

              <div className="form-actions">
                <Button
                  variant="ghost"
                  type="button"
                  onClick={() => {
                    setEditTodo(null);
                    setEditEvidence(null);
                    setEditChecked(false);
                    setEditError("");
                  }}
                >
                  Hủy
                </Button>
                <Button
                  type="submit"
                  disabled={!editForm.title.trim() || !editForm.priority || updateMutation.isPending}
                >
                  {updateMutation.isPending ? "Đang lưu..." : "Lưu thay đổi"}
                </Button>
              </div>
            </form>
        </Modal>
      )}
    </div>
  );
}
