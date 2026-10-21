import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, Plus, Trash2 } from "lucide-react";
import { api } from "../../lib/apiClient";
import type { Note, Todo } from "../../lib/types";
import {
  Button,
  Card,
  Empty,
  ErrorBox,
  Loading,
  PageHeader,
} from "../../components/ui";
export function TodosPage() {
  const qc = useQueryClient();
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
      qc.invalidateQueries({ queryKey: ["todos", noteId] });
    },
  });
  const toggle = async (t: Todo) => {
    await api.patch(
      `/todos/${t.id}/${t.isCompleted ? "uncomplete" : "complete"}`,
    );
    qc.invalidateQueries({ queryKey: ["todos", noteId] });
  };
  return (
    <div className="content">
      <PageHeader eyebrow="Tiến độ công việc" title="Công việc" />
      <Card style={{ marginBottom: 16 }}>
        <div
          className="form-grid"
          style={{ gridTemplateColumns: "2fr 1fr auto" }}
        >
          <label>
            <span className="label">Chọn ghi chú</span>
            <select
              className="select"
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
                      ? "Chọn note để xem todo"
                      : "Chưa có ghi chú"}
              </option>
              {notes.data?.map((n) => (
                <option value={n.id} key={n.id}>
                  {n.title}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span className="label">Độ ưu tiên</span>
            <select
              className="select"
              value={priority}
              onChange={(e) => setPriority(e.target.value)}
            >
              <option value="1">Thấp</option>
              <option value="2">Trung bình</option>
              <option value="3">Cao</option>
              <option value="4">Khẩn cấp</option>
            </select>
          </label>
          <Button
            style={{ alignSelf: "end" }}
            disabled={!noteId || !title.trim() || add.isPending}
            onClick={() => add.mutate()}
          >
            <Plus size={16} /> Thêm
          </Button>
        </div>
        <input
          className="input"
          style={{ marginTop: 16 }}
          placeholder="Viết công việc mới..."
          value={title}
          onChange={(e) => setTitle(e.target.value)}
        />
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
