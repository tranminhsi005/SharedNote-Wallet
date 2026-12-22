import { FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { motion } from 'framer-motion';
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarDays, MessageCircle, Pin, Plus, RotateCcw, Search, Trash2, X } from 'lucide-react';
import { api } from '../../lib/apiClient';
import type { ApiResponse, Comment, Note, SharedUser, Todo } from '../../lib/types';
import { date, dateTime, extractApiError, priorityLabel, unwrapList } from '../../lib/format';
import { AssetIcon, Button, Card, Empty, ErrorBox, Loading, Modal, PageHeader, Pagination } from '../../components/ui';
import { VoiceEvidenceBanner, focusFirstMissingField } from '../ai-agent/VoiceEvidenceBanner';
import type { AiDraftHandoffState, VoiceDraftMissingField } from '../ai-agent/types';
import { TodoProgressBar } from './TodoProgressBar';

function toLocalDateTimeInput(iso?: string | null): string {
  if (!iso) return '';
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${parsed.getFullYear()}-${pad(parsed.getMonth() + 1)}-${pad(parsed.getDate())}T${pad(parsed.getHours())}:${pad(parsed.getMinutes())}`;
}

function foldVietnameseText(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[đĐ]/g, 'd')
    .toLowerCase()
    .trim();
}

function NoteCard({
  note,
  onAction,
  highlighted,
}: {
  note: Note;
  onAction: (path: string, method: 'post' | 'delete') => void;
  highlighted?: boolean;
}) {
  return (
    <Card
      id={`note-card-${note.id}`}
      className={`interactive ${highlighted ? 'ai-found-highlight' : ''}`}
      style={{ borderColor: note.color || undefined }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 10 }}>
        <Link to={`/notes/${note.id}`} className="h2" style={{ color: '#fff', textDecoration: 'none' }}>
          {note.title || 'Không tiêu đề'}
        </Link>
        <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
          <span className="badge">
            {note.permission === 1
              ? 'Viewer'
              : note.permission === 2
                ? 'Commenter'
                : note.permission === 3
                  ? 'Editor'
                  : 'Owner'}
          </span>
          {note.isExpired && <span className="badge badge-danger">Đã hết hạn</span>}
        </div>
      </div>
      <p className="muted note-preview" style={{ fontSize: 13 }}>
        {note.content?.trim() || 'Chưa có nội dung'}
      </p>
      <TodoProgressBar
        completed={note.completedTodoCount ?? 0}
        total={note.totalTodoCount ?? 0}
      />
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <small className="muted">
          {dateTime(note.updatedAt)}
          {note.expiresAt ? ` · Hạn ghi chú ${dateTime(note.expiresAt)}` : ''}
          {note.nextTodoDueDate ? ` · Hạn việc ${dateTime(note.nextTodoDueDate)}` : ''}
        </small>
        <div style={{ display: 'flex', gap: 6 }}>
          <button
            className="icon-btn"
            onClick={() => onAction(`/notes/${note.id}/${note.isPinned ? 'unpin' : 'pin'}`, 'post')}
            aria-label="Ghim"
          >
            <Pin size={15} />
          </button>
          <button
            className="icon-btn"
            onClick={() => {
              const shared = !note.canManage;
              if (
                window.confirm(
                  shared
                    ? 'Xóa ghi chú này khỏi danh sách của bạn?'
                    : 'Bạn có chắc muốn xóa ghi chú này?',
                )
              ) {
                onAction(`/notes/${note.id}${shared ? '/hide' : ''}`, 'delete');
              }
            }}
            aria-label={note.canManage ? 'Xóa ghi chú' : 'Xóa khỏi danh sách'}
          >
            <Trash2 size={15} />
          </button>
        </div>
      </div>
    </Card>
  );
}

export function NotesPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [view, setView] = useState<'active' | 'expired'>('active');
  const [show, setShow] = useState(false);
  const [aiEvidence, setAiEvidence] = useState<AiDraftHandoffState | null>(null);
  const [aiChecked, setAiChecked] = useState(false);
  const [highlightedNoteId, setHighlightedNoteId] = useState<string | null>(null);
  const [pinHint, setPinHint] = useState<{ noteId: string; title: string; isPin: boolean } | null>(null);
  const [createError, setCreateError] = useState('');
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState({
    title: '',
    content: '',
    color: '',
    expiresAt: '',
    hasRecurringReminder: false,
    recurrenceUnit: 'day',
    recurrenceInterval: '1',
    recurrenceAt: '',
  });
  const locatedPinTargetRef = useRef<string | null>(null);
  const queryClient = useQueryClient();

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft) return;
    if (aiDraft.intent === 'open_note') {
      const q = aiDraft.draft.searchQuery ?? aiDraft.draft.targetName ?? '';
      setSearchInput(q);
      setSearch(q.trim());
      setPage(1);
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }
    if (aiDraft.intent === 'pin_note') {
      const targetId = aiDraft.draft.targetId ?? null;
      const targetTitle = aiDraft.draft.targetName ?? aiDraft.draft.searchQuery ?? '';
      // Keep all notes visible instead of filtering down to only the pinned note
      setSearchInput('');
      setSearch('');
      setView('active');
      locatedPinTargetRef.current = null;
      if (targetId) {
        setHighlightedNoteId(targetId);
        setPinHint({ noteId: targetId, title: targetTitle, isPin: aiDraft.draft.notePinAction !== false });
      }
      navigate(location.pathname + location.search, { replace: true, state: null });
      return;
    }
    if (aiDraft.intent !== 'create_note') return;
    setCreateError('');
    setForm({
      title: aiDraft.draft.noteTitle ?? '',
      content: aiDraft.draft.noteContent ?? '',
      color: aiDraft.draft.noteColor ?? '',
      expiresAt: toLocalDateTimeInput(aiDraft.draft.noteExpiresAt),
      hasRecurringReminder: Boolean(aiDraft.draft.hasRecurringReminder),
      recurrenceUnit: aiDraft.draft.recurrenceUnit ?? 'day',
      recurrenceInterval: aiDraft.draft.recurrenceInterval ? String(aiDraft.draft.recurrenceInterval) : '1',
      recurrenceAt: toLocalDateTimeInput(aiDraft.draft.recurrenceAt),
    });
    setAiEvidence(aiDraft);
    setAiChecked(false);
    setShow(true);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  const createMissing = useMemo<VoiceDraftMissingField[]>(() => {
    if (!aiEvidence) return [];
    const items: VoiceDraftMissingField[] = [];
    if (!form.title.trim()) {
      items.push({ field: 'noteTitle', label: 'Tiêu đề ghi chú', required: true, suggestion: 'Nhập tiêu đề cho ghi chú' });
    }
    if (!form.content.trim()) {
      items.push({ field: 'noteContent', label: 'Nội dung ghi chú', required: false, suggestion: 'Bổ sung nội dung chi tiết nếu cần' });
    }
    if (!form.expiresAt && !form.hasRecurringReminder) {
      items.push({ field: 'noteExpiresAt', label: 'Thời hạn (tùy chọn)', required: false, suggestion: 'Chọn ngày giờ hết hạn nếu muốn' });
    }
    return items;
  }, [aiEvidence, form.content, form.expiresAt, form.hasRecurringReminder, form.title]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setSearch(searchInput.trim());
      setPage(1);
    }, 200);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  const query = useQuery({
    queryKey: ['notes', search, page, view],
    queryFn: async () => {
      const response = await api.get<any>('/notes', {
        params: {
          page,
          pageSize: 9,
          search: search || undefined,
          isExpired: view === 'expired',
          sortBy: 'updatedAt',
          sortDirection: 'desc',
        },
      });
      const raw = response.data;
      return {
        items: raw.items ?? raw.data ?? [],
        pagination: raw.pagination ?? { page, pageSize: 9, totalItems: 0, totalPages: 1 },
      };
    },
  });

  const create = async () => {
    if (form.expiresAt && new Date(form.expiresAt) <= new Date()) {
      setCreateError('Thời hạn ghi chú phải nằm trong tương lai.');
      return;
    }
    setCreateError('');
    setCreating(true);
    try {
      await api.post('/notes', {
        ...form,
        expiresAt: form.expiresAt ? new Date(form.expiresAt).toISOString() : null,
        recurrenceInterval: form.hasRecurringReminder ? Number(form.recurrenceInterval) : null,
        recurrenceAt:
          form.hasRecurringReminder && form.recurrenceAt
            ? new Date(form.recurrenceAt).toISOString()
            : null,
      });
      setShow(false);
      setAiEvidence(null);
      setForm({
        title: '',
        content: '',
        color: '',
        expiresAt: '',
        hasRecurringReminder: false,
        recurrenceUnit: 'day',
        recurrenceInterval: '1',
        recurrenceAt: '',
      });
      queryClient.invalidateQueries({ queryKey: ['notes'] });
    } catch (err: any) {
      setCreateError(extractApiError(err, 'Không thể tạo ghi chú. Vui lòng kiểm tra lại thông tin.'));
    } finally {
      setCreating(false);
    }
  };

  const action = async (path: string, method: 'post' | 'delete') => {
    await api[method](path);
    if (path.endsWith('/pin') || path.endsWith('/unpin')) {
      setPinHint(null);
      setHighlightedNoteId(null);
    }
    queryClient.invalidateQueries({ queryKey: ['notes'] });
    queryClient.invalidateQueries({ queryKey: ['trash'] });
  };

  const closeCreateModal = () => {
    setShow(false);
    setAiEvidence(null);
    setAiChecked(false);
    setCreateError('');
  };

  const pagination = query.data?.pagination;

  useEffect(() => {
    if (!highlightedNoteId || query.isLoading || query.isFetching || !query.data) return;

    if (query.data.items.some((n: Note) => n.id === highlightedNoteId)) {
      const timer = window.setTimeout(() => {
        document.getElementById(`note-card-${highlightedNoteId}`)?.scrollIntoView({
          behavior: 'smooth',
          block: 'center',
        });
      }, 100);
      return () => window.clearTimeout(timer);
    }

    if ((query.data.pagination?.totalPages ?? 1) <= 1 || locatedPinTargetRef.current === highlightedNoteId) {
      return;
    }

    locatedPinTargetRef.current = highlightedNoteId;
    let cancelled = false;
    void api
      .get<any>('/notes', {
        params: {
          page: 1,
          pageSize: 100,
          isExpired: view === 'expired',
          sortBy: 'updatedAt',
          sortDirection: 'desc',
        },
      })
      .then(response => {
        if (cancelled) return;
        const items: Note[] = response.data?.items ?? response.data?.data ?? [];
        const idx = items.findIndex(n => n.id === highlightedNoteId);
        if (idx >= 0) {
          setPage(Math.floor(idx / 9) + 1);
        }
      })
      .catch(() => {
        // Leave current page untouched if page-locator lookup fails
      });

    return () => {
      cancelled = true;
    };
  }, [highlightedNoteId, query.data, query.isFetching, query.isLoading, view]);

  return (
    <div className="content notes-v1">
      <PageHeader
        eyebrow=""
        title="Ghi chú"
        action={
          <Button
            onClick={() => {
              setAiEvidence(null);
              setCreateError('');
              setShow(true);
            }}
          >
            <AssetIcon name="add.png" size={16} /> Tạo ghi chú
          </Button>
        }
      />
      <div className="notes-view-switch" role="tablist" aria-label="Lọc ghi chú">
        <motion.span
          className={`notes-view-active-pill ${view === 'expired' ? 'expired' : ''}`}
          animate={{ left: view === 'active' ? 6 : 105, width: view === 'active' ? 91 : 142 }}
          transition={{ type: 'spring', stiffness: 260, damping: 25, mass: 0.8 }}
        />
        <button
          role="tab"
          aria-selected={view === 'active'}
          className={`notes-view-button ${view === 'active' ? 'active' : ''}`}
          onClick={() => {
            setView('active');
            setPage(1);
          }}
        >
          Ghi chú
        </button>
        <button
          role="tab"
          aria-selected={view === 'expired'}
          className={`notes-view-button ${view === 'expired' ? 'active expired' : ''}`}
          onClick={() => {
            setView('expired');
            setPage(1);
          }}
        >
          Ghi chú quá hạn
        </button>
      </div>
      <div style={{ marginBottom: 18, position: 'relative' }}>
        <Search
          size={17}
          className="muted"
          style={{ position: 'absolute', left: 14, top: '50%', transform: 'translateY(-50%)', pointerEvents: 'none' }}
        />
        <input
          id="notes-search"
          className="input"
          style={{ paddingLeft: 42, paddingRight: searchInput ? 38 : 14 }}
          placeholder="Tìm kiếm theo tiêu đề hoặc nội dung..."
          value={searchInput}
          onChange={event => setSearchInput(event.target.value)}
          autoComplete="off"
        />
        {searchInput && (
          <button
            type="button"
            aria-label="Xóa tìm kiếm"
            onClick={() => {
              setSearchInput('');
              document.getElementById('notes-search')?.focus();
            }}
            style={{
              position: 'absolute',
              right: 10,
              top: '50%',
              transform: 'translateY(-50%)',
              background: 'transparent',
              border: 'none',
              cursor: 'pointer',
              display: 'flex',
              alignItems: 'center',
              padding: 4,
              borderRadius: 6,
              color: 'var(--muted)',
              transition: 'color 0.2s',
            }}
            onMouseEnter={e => (e.currentTarget.style.color = '#fff')}
            onMouseLeave={e => (e.currentTarget.style.color = 'var(--muted)')}
          >
            <X size={15} />
          </button>
        )}
      </div>
      {pinHint && (
        <div className="ai-form-checkbar" style={{ marginBottom: 12 }}>
          <div className="ai-form-checkbar-row">
            <div className="ai-form-checkbar-meta">
              <span className="ai-form-checkbar-tag">Nháp AI</span>
              <span className="ai-form-checkbar-status is-ready">
                Bấm biểu tượng Ghim ở ghi chú “{pinHint.title}” để tự {pinHint.isPin ? 'ghim' : 'bỏ ghim'}.
              </span>
            </div>
            <button
              type="button"
              className="ai-check-dismiss"
              onClick={() => {
                setPinHint(null);
                setHighlightedNoteId(null);
              }}
              aria-label="Ẩn gợi ý"
            >
              <X size={13} />
            </button>
          </div>
        </div>
      )}
      {query.isLoading ? (
        <Loading />
      ) : query.isError ? (
        <ErrorBox onRetry={() => query.refetch()} />
      ) : query.data?.items.length ? (
        <div
          className="grid notes-grid"
          style={{
            gridTemplateColumns: 'repeat(auto-fill,minmax(260px,1fr))',
            opacity: query.isFetching ? 0.5 : 1,
            transition: 'opacity 0.2s',
          }}
        >
          {query.data.items.map((note: Note) => (
            <NoteCard
              key={note.id}
              note={note}
              onAction={action}
              highlighted={highlightedNoteId === note.id}
            />
          ))}
        </div>
      ) : (
        <Card>
          <Empty
            title={
              search
                ? 'Không tìm thấy ghi chú'
                : view === 'expired'
                  ? 'Chưa có ghi chú quá hạn'
                  : 'Chưa có ghi chú'
            }
          >
            {view === 'expired'
              ? 'Các ghi chú đến hạn hoặc có công việc quá hạn sẽ hiển thị ở đây.'
              : 'Hãy tạo ghi chú đầu tiên.'}
          </Empty>
        </Card>
      )}
      {!!pagination && <Pagination page={page} totalPages={pagination.totalPages} onChange={setPage} />}
      {show && (
        <Modal id="ai-create-note-modal" width="min(560px,calc(100% - 32px))">
          <div className="page-header" style={{ marginBottom: 20 }}>
            <h2 className="h2">Ghi chú mới</h2>
            <button className="icon-btn" onClick={closeCreateModal}>
              <X size={16} />
            </button>
          </div>
          <VoiceEvidenceBanner
            handoff={aiEvidence}
            liveMissing={createMissing}
            checked={aiChecked}
            onCheckMissing={() => {
              setAiChecked(true);
              focusFirstMissingField('#ai-create-note-modal');
            }}
            onDismiss={() => {
              setAiEvidence(null);
              setAiChecked(false);
            }}
          />
          <form
            className="form-grid"
            onSubmit={(event: FormEvent) => {
              event.preventDefault();
              void create();
            }}
          >
            <label>
              <span className="label">Tiêu đề</span>
              <input
                className={`input ${aiChecked && !form.title.trim() ? 'is-missing' : ''}`}
                required
                value={form.title}
                onChange={event => setForm({ ...form, title: event.target.value })}
              />
            </label>
            <label>
              <span className="label">Nội dung</span>
              <textarea
                className={`textarea ${aiChecked && !form.content.trim() ? 'is-missing' : ''}`}
                value={form.content}
                onChange={event => setForm({ ...form, content: event.target.value })}
              />
            </label>
            <label>
              <span className="label">Hết hạn (tùy chọn)</span>
              <input
                className={`input ${aiChecked && !form.expiresAt && !form.hasRecurringReminder ? 'is-missing' : ''}`}
                type="datetime-local"
                value={form.expiresAt}
                onChange={event => setForm({ ...form, expiresAt: event.target.value })}
              />
            </label>
            <label className="checkbox-row">
              <input
                type="checkbox"
                checked={form.hasRecurringReminder}
                onChange={event => setForm({ ...form, hasRecurringReminder: event.target.checked })}
              />
              <span>Nhắc nhở định kỳ</span>
            </label>
            {form.hasRecurringReminder && (
              <>
                <div className="form-grid" style={{ gridTemplateColumns: '1fr 1fr' }}>
                  <label>
                    <span className="label">Lặp theo</span>
                    <select
                      className="select"
                      value={form.recurrenceUnit}
                      onChange={event => setForm({ ...form, recurrenceUnit: event.target.value })}
                    >
                      <option value="day">Ngày</option>
                      <option value="month">Tháng</option>
                      <option value="year">Năm</option>
                    </select>
                  </label>
                  <label>
                    <span className="label">Mỗi</span>
                    <input
                      className="input"
                      type="number"
                      min="1"
                      value={form.recurrenceInterval}
                      onChange={event => setForm({ ...form, recurrenceInterval: event.target.value })}
                    />
                  </label>
                </div>
                <label>
                  <span className="label">Bắt đầu nhắc lúc</span>
                  <input
                    className="input"
                    required
                    type="datetime-local"
                    value={form.recurrenceAt || form.expiresAt}
                    onChange={event => setForm({ ...form, recurrenceAt: event.target.value })}
                  />
                </label>
              </>
            )}
            <label>
              <span className="label">Màu ghi chú (tùy chọn)</span>
              <input
                type="color"
                value={form.color || '#C6FF3D'}
                onChange={event => setForm({ ...form, color: event.target.value })}
                style={{
                  width: 64,
                  height: 40,
                  padding: 3,
                  background: 'transparent',
                  border: '1px solid var(--border)',
                  borderRadius: 8,
                }}
              />
            </label>
            {createError && <div className="inline-error">{createError}</div>}
            <div className="form-actions">
              <Button variant="ghost" type="button" onClick={closeCreateModal}>
                Hủy
              </Button>
              <Button type="submit" disabled={creating}>
                {creating ? 'Đang tạo...' : 'Tạo ghi chú'}
              </Button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
}

function ShareDialog({
  noteId,
  shares,
  initialDraft,
  evidence,
  onDismissEvidence,
  onClose,
  onRefresh,
}: {
  noteId: string;
  shares: SharedUser[];
  initialDraft?: { usernameOrEmail?: string; permission?: string } | null;
  evidence?: AiDraftHandoffState | null;
  onDismissEvidence?: () => void;
  onClose: () => void;
  onRefresh: () => void;
}) {
  const [usernameOrEmail, setUsernameOrEmail] = useState(initialDraft?.usernameOrEmail ?? '');
  const [permission, setPermission] = useState(initialDraft ? (initialDraft.permission ?? '') : '1');
  const [checked, setChecked] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    setChecked(false);
  }, [evidence]);

  const missing = useMemo<VoiceDraftMissingField[]>(() => {
    if (!evidence) return [];
    const items: VoiceDraftMissingField[] = [];
    if (!usernameOrEmail.trim()) {
      items.push({
        field: 'shareUsernameOrEmail',
        label: 'Người nhận chia sẻ',
        required: true,
        suggestion: 'Nhập username hoặc email người nhận',
      });
    }
    if (!permission) {
      items.push({
        field: 'notePermission',
        label: 'Quyền truy cập',
        required: true,
        suggestion: 'Chọn Viewer, Commenter hoặc Editor',
      });
    }
    return items;
  }, [evidence, permission, usernameOrEmail]);

  const addShare = async () => {
    if (!usernameOrEmail.trim() || !permission) return;
    setError('');
    try {
      await api.post(`/notes/${noteId}/shares`, {
        usernameOrEmail: usernameOrEmail.trim(),
        permission: Number(permission),
      });
      setUsernameOrEmail('');
      setChecked(false);
      onDismissEvidence?.();
      onRefresh();
    } catch (requestError: any) {
      setError(extractApiError(requestError, 'Không tìm thấy người dùng này.'));
    }
  };

  const updateShare = async (userId: string, value: string) => {
    await api.put(`/notes/${noteId}/shares/${userId}`, null, { params: { permission: Number(value) } });
    onRefresh();
  };

  const revokeShare = async (userId: string) => {
    await api.delete(`/notes/${noteId}/shares/${userId}`);
    onRefresh();
  };

  return (
    <Modal id="ai-share-note-modal" width="min(680px,calc(100% - 32px))">
      <div className="page-header" style={{ marginBottom: 18 }}>
        <h2 className="h2">Chia sẻ ghi chú</h2>
        <button className="icon-btn" onClick={onClose}>
          <X size={16} />
        </button>
      </div>
      <VoiceEvidenceBanner
        handoff={evidence ?? null}
        liveMissing={missing}
        checked={checked}
        onCheckMissing={() => {
          setChecked(true);
          focusFirstMissingField('#ai-share-note-modal');
        }}
        onDismiss={() => {
          setChecked(false);
          onDismissEvidence?.();
        }}
      />
      <div className="share-input-row" style={{ display: 'flex', gap: 8, marginBottom: 8 }}>
        <input
          className={`input ${checked && !usernameOrEmail.trim() ? 'is-missing' : ''}`}
          placeholder="Username hoặc email"
          value={usernameOrEmail}
          onChange={event => setUsernameOrEmail(event.target.value)}
        />
        <select
          className={`select ${checked && !permission ? 'is-missing' : ''}`}
          value={permission}
          onChange={event => setPermission(event.target.value)}
        >
          <option value="" disabled>-- Chọn quyền --</option>
          <option value="1">Viewer</option>
          <option value="2">Commenter</option>
          <option value="3">Editor</option>
        </select>
        <Button disabled={!usernameOrEmail.trim() || !permission} onClick={addShare}>
          Thêm
        </Button>
      </div>
      {error && <div className="inline-error">{error}</div>}
      <div className="list">
        {shares.map(item => (
          <div className="list-row" key={item.userId}>
            <div className="grow">
              <strong>{item.fullName || item.username}</strong>
              <small className="muted" style={{ display: 'block' }}>{item.username}</small>
            </div>
            <select
              className="select"
              value={String(item.permission)}
              onChange={event => void updateShare(item.userId, event.target.value)}
              style={{ width: 125 }}
            >
              <option value="1">Viewer</option>
              <option value="2">Commenter</option>
              <option value="3">Editor</option>
            </select>
            <button
              className="icon-btn"
              onClick={() => void revokeShare(item.userId)}
              aria-label="Thu hồi quyền"
            >
              <Trash2 size={15} />
            </button>
          </div>
        ))}
      </div>
    </Modal>
  );
}

export function NoteDetailPage() {
  const { noteId } = useParams();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [editing, setEditing] = useState(false);
  const [shareOpen, setShareOpen] = useState(false);
  const [shareDraft, setShareDraft] = useState<{ usernameOrEmail?: string; permission?: string } | null>(null);
  const [shareEvidence, setShareEvidence] = useState<AiDraftHandoffState | null>(null);
  const [noteEditEvidence, setNoteEditEvidence] = useState<AiDraftHandoffState | null>(null);
  const [noteEditChecked, setNoteEditChecked] = useState(false);
  const [todoEvidence, setTodoEvidence] = useState<AiDraftHandoffState | null>(null);
  const [todoChecked, setTodoChecked] = useState(false);
  const [commentEvidence, setCommentEvidence] = useState<AiDraftHandoffState | null>(null);
  const [commentChecked, setCommentChecked] = useState(false);
  const [pendingDraft, setPendingDraft] = useState<AiDraftHandoffState | null>(null);
  const [highlightedTodoIds, setHighlightedTodoIds] = useState<string[]>([]);
  const [todoToggleHint, setTodoToggleHint] = useState<string | null>(null);
  const [noteError, setNoteError] = useState('');
  const [todoError, setTodoError] = useState('');
  const [commentError, setCommentError] = useState('');
  const commentInputRef = useRef<HTMLInputElement | null>(null);
  const [comment, setComment] = useState('');
  const [editingComment, setEditingComment] = useState<{ id: string; content: string } | null>(null);
  const [form, setForm] = useState<Note | null>(null);
  const [todoDialog, setTodoDialog] = useState<{ open: boolean; id?: string }>({ open: false });
  const [bulkTodoOpen, setBulkTodoOpen] = useState(false);
  const [bulkTodoRows, setBulkTodoRows] = useState<Array<{ title: string; priority: string; dueDate: string }>>([]);
  const [bulkTodoEvidence, setBulkTodoEvidence] = useState<AiDraftHandoffState | null>(null);
  const [bulkTodoChecked, setBulkTodoChecked] = useState(false);
  const [bulkTodoError, setBulkTodoError] = useState('');
  const [bulkTodoSaving, setBulkTodoSaving] = useState(false);
  const [todoForm, setTodoForm] = useState({ title: '', priority: '2', dueDate: '' });

  const noteQuery = useQuery({
    queryKey: ['note', noteId],
    queryFn: async () => (await api.get<ApiResponse<Note>>(`/notes/${noteId}`)).data.data,
    enabled: !!noteId,
  });
  const comments = useQuery({
    queryKey: ['comments', noteId],
    queryFn: async () => unwrapList<Comment>((await api.get<any>(`/notes/${noteId}/comments`)).data),
    enabled: !!noteId,
  });
  const shares = useQuery({
    queryKey: ['shares', noteId],
    queryFn: async () => unwrapList<SharedUser>((await api.get<any>(`/notes/${noteId}/shares`)).data),
    enabled: !!noteId && !!noteQuery.data?.canManage,
  });
  const todos = useQuery({
    queryKey: ['todos', noteId],
    queryFn: async () => unwrapList<Todo>((await api.get<any>(`/notes/${noteId}/todos`)).data),
    enabled: !!noteId,
  });

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft) return;
    setPendingDraft(aiDraft);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  useEffect(() => {
    if (!pendingDraft) return;
    if (pendingDraft.intent === 'share_note') {
      setShareDraft({
        usernameOrEmail: pendingDraft.draft.shareUsernameOrEmail ?? '',
        permission: pendingDraft.draft.notePermission ? String(pendingDraft.draft.notePermission) : '',
      });
      setShareEvidence(pendingDraft);
      setShareOpen(true);
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'add_comment') {
      setComment(pendingDraft.draft.commentContent ?? '');
      setCommentEvidence(pendingDraft);
      setCommentChecked(false);
      setPendingDraft(null);
      window.setTimeout(() => commentInputRef.current?.focus(), 140);
      return;
    }
    if (pendingDraft.intent === 'update_note' && noteQuery.data) {
      setForm({
        ...noteQuery.data,
        title: pendingDraft.draft.noteTitle?.trim() ? pendingDraft.draft.noteTitle : noteQuery.data.title,
        content:
          pendingDraft.draft.noteContent !== null && pendingDraft.draft.noteContent !== undefined
            ? pendingDraft.draft.noteContent
            : (noteQuery.data.content ?? ''),
        color: pendingDraft.draft.noteColor ?? noteQuery.data.color,
        expiresAt: pendingDraft.draft.noteExpiresAt ?? noteQuery.data.expiresAt,
      });
      setNoteEditEvidence(pendingDraft);
      setNoteEditChecked(false);
      setEditing(true);
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'create_todo') {
      const draftItems = pendingDraft.draft.todoItems;
      if (draftItems && draftItems.length > 1) {
        setBulkTodoRows(
          draftItems.map(item => ({
            title: item.title ?? '',
            priority: item.priority ? String(item.priority) : '',
            dueDate: toLocalDateTimeInput(item.dueDate),
          })),
        );
        setBulkTodoEvidence(pendingDraft);
        setBulkTodoChecked(false);
        setBulkTodoError('');
        setBulkTodoOpen(true);
        setPendingDraft(null);
        return;
      }
      setTodoForm({
        title: pendingDraft.draft.todoTitle ?? '',
        priority: pendingDraft.draft.todoPriority ? String(pendingDraft.draft.todoPriority) : '',
        dueDate: toLocalDateTimeInput(pendingDraft.draft.todoDueDate),
      });
      setTodoEvidence(pendingDraft);
      setTodoChecked(false);
      setTodoDialog({ open: true });
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'update_todo' && !todos.isLoading) {
      const existing = (todos.data || []).find((t: Todo) => t.id === pendingDraft.draft.todoId);
      setTodoForm({
        title: pendingDraft.draft.todoTitle?.trim() ? pendingDraft.draft.todoTitle : (existing?.title ?? ''),
        priority: pendingDraft.draft.todoPriority
          ? String(pendingDraft.draft.todoPriority)
          : existing
            ? String(existing.priority)
            : '',
        dueDate: pendingDraft.draft.todoDueDate
          ? toLocalDateTimeInput(pendingDraft.draft.todoDueDate)
          : toLocalDateTimeInput(existing?.dueDate),
      });
      setTodoEvidence(pendingDraft);
      setTodoChecked(false);
      setTodoDialog({ open: true, id: existing?.id ?? pendingDraft.draft.todoId ?? undefined });
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'open_todo') {
      const targetTodoId = pendingDraft.draft.todoId ?? null;
      if (targetTodoId) {
        setHighlightedTodoIds([targetTodoId]);
        window.setTimeout(() => {
          document.getElementById(`todo-${targetTodoId}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }, 160);
      }
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'toggle_todo') {
      const ids = pendingDraft.draft.todoIds?.length
        ? pendingDraft.draft.todoIds
        : pendingDraft.draft.todoId
          ? [pendingDraft.draft.todoId]
          : [];
      void todos.refetch();
      if (ids.length) {
        setHighlightedTodoIds(ids);
        const actionLabel =
          pendingDraft.draft.todoCompleteAction === false ? 'bỏ đánh dấu hoàn thành' : 'đánh dấu hoàn thành';
        setTodoToggleHint(`SH đã ${actionLabel} ${ids.length} công việc được tô sáng.`);
        window.setTimeout(() => {
          document.getElementById(`todo-${ids[0]}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }, 160);
      }
      setPendingDraft(null);
      return;
    }
    if (pendingDraft.intent === 'update_comment' && !comments.isLoading) {
      const targetCommentId = pendingDraft.draft.commentId ?? null;
      const editableComments = (comments.data || []).filter((c: Comment) => c.canEdit);
      const foldedQuery = pendingDraft.draft.searchQuery?.trim()
        ? foldVietnameseText(pendingDraft.draft.searchQuery)
        : '';
      const matchedComment =
        (targetCommentId ? editableComments.find((c: Comment) => c.id === targetCommentId) : undefined) ??
        (foldedQuery
          ? editableComments.find((c: Comment) => foldVietnameseText(c.content) === foldedQuery) ??
            editableComments.find((c: Comment) => foldVietnameseText(c.content).includes(foldedQuery))
          : undefined) ??
        editableComments[0];
      if (matchedComment) {
        setEditingComment({
          id: matchedComment.id,
          content: pendingDraft.draft.commentContent?.trim()
            ? pendingDraft.draft.commentContent
            : matchedComment.content,
        });
        window.setTimeout(() => {
          document.getElementById(`comment-${matchedComment.id}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }, 160);
      }
      setPendingDraft(null);
    }
  }, [pendingDraft, noteQuery.data, todos.data, todos.isLoading, comments.data, comments.isLoading]);

  useEffect(() => {
    const commentId = searchParams.get('comment');
    if (!commentId || comments.isLoading) return;
    const timer = window.setTimeout(
      () => document.getElementById(`comment-${commentId}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' }),
      120,
    );
    return () => window.clearTimeout(timer);
  }, [comments.data, comments.isLoading, searchParams]);

  const sortedTodos = useMemo(
    () =>
      [...(todos.data || [])].sort(
        (a: Todo, b: Todo) =>
          Number(a.isCompleted) - Number(b.isCompleted) ||
          b.priority - a.priority ||
          (a.dueDate || '9999').localeCompare(b.dueDate || '9999'),
      ),
    [todos.data],
  );

  const saveNote = async () => {
    if (!form) return;
    if (form.expiresAt && new Date(form.expiresAt) <= new Date()) {
      setNoteError('Thời hạn ghi chú phải nằm trong tương lai.');
      return;
    }
    setNoteError('');
    try {
      await api.put(`/notes/${noteId}`, {
        title: form.title,
        content: form.content || '',
        color: form.color || null,
        expiresAt: form.expiresAt ? new Date(form.expiresAt).toISOString() : null,
      });
      setEditing(false);
      setForm(null);
      setNoteEditEvidence(null);
      await noteQuery.refetch();
      queryClient.invalidateQueries({ queryKey: ['notes'] });
    } catch (err: any) {
      setNoteError(extractApiError(err, 'Không thể lưu ghi chú.'));
    }
  };

  const addComment = async () => {
    if (!comment.trim() || !noteQuery.data?.canComment) return;
    setCommentError('');
    try {
      await api.post(`/notes/${noteId}/comments`, { content: comment.trim() });
      setComment('');
      setCommentEvidence(null);
      queryClient.invalidateQueries({ queryKey: ['comments', noteId] });
    } catch (err: any) {
      setCommentError(extractApiError(err, 'Không thể gửi bình luận.'));
    }
  };

  const saveComment = async () => {
    if (!editingComment?.content.trim()) return;
    await api.put(`/comments/${editingComment.id}`, { content: editingComment.content.trim() });
    setEditingComment(null);
    queryClient.invalidateQueries({ queryKey: ['comments', noteId] });
  };

  const deleteComment = async (id: string) => {
    await api.delete(`/comments/${id}`);
    queryClient.invalidateQueries({ queryKey: ['comments', noteId] });
  };

  const openTodo = (todo?: Todo) => {
    setTodoError('');
    setTodoEvidence(null);
    setTodoForm(
      todo
        ? {
            title: todo.title,
            priority: String(todo.priority),
            dueDate: toLocalDateTimeInput(todo.dueDate),
          }
        : { title: '', priority: '2', dueDate: '' },
    );
    setTodoDialog({ open: true, id: todo?.id });
  };

  const closeTodoDialog = () => {
    setTodoDialog({ open: false });
    setTodoEvidence(null);
    setTodoChecked(false);
    setTodoError('');
  };

  const closeBulkTodoDialog = () => {
    setBulkTodoOpen(false);
    setBulkTodoEvidence(null);
    setBulkTodoChecked(false);
    setBulkTodoError('');
  };

  const saveTodo = async () => {
    if (!todoForm.title.trim() || !todoForm.priority) return;
    if (todoForm.dueDate && new Date(todoForm.dueDate) <= new Date()) {
      setTodoError('Hạn công việc phải nằm trong tương lai.');
      return;
    }
    setTodoError('');
    const payload = {
      title: todoForm.title.trim(),
      description: null,
      priority: Number(todoForm.priority),
      dueDate: todoForm.dueDate ? new Date(todoForm.dueDate).toISOString() : null,
      position: sortedTodos.filter((item: Todo) => !item.isCompleted).length,
    };
    try {
      if (todoDialog.id) await api.put(`/todos/${todoDialog.id}`, payload);
      else await api.post(`/notes/${noteId}/todos`, payload);
      setTodoDialog({ open: false });
      setTodoEvidence(null);
      queryClient.invalidateQueries({ queryKey: ['todos'] });
      queryClient.invalidateQueries({ queryKey: ['notes'] });
      queryClient.invalidateQueries({ queryKey: ['note', noteId] });
    } catch (err: any) {
      setTodoError(extractApiError(err, 'Không thể lưu công việc.'));
    }
  };

  const toggleTodo = async (todo: Todo) => {
    const previousTodos = queryClient.getQueryData<Todo[]>(['todos', noteId]);
    const nextCompleted = !todo.isCompleted;
    if (previousTodos) {
      queryClient.setQueryData<Todo[]>(
        ['todos', noteId],
        previousTodos.map((item) =>
          item.id === todo.id ? { ...item, isCompleted: nextCompleted } : item,
        ),
      );
    }
    try {
      await api.patch(`/todos/${todo.id}/${todo.isCompleted ? 'uncomplete' : 'complete'}`);
      queryClient.invalidateQueries({ queryKey: ['todos'] });
      queryClient.invalidateQueries({ queryKey: ['notes'] });
      queryClient.invalidateQueries({ queryKey: ['note', noteId] });
    } catch {
      if (previousTodos) {
        queryClient.setQueryData(['todos', noteId], previousTodos);
      }
    }
  };

  const saveBulkTodos = async () => {
    const validRows = bulkTodoRows.filter(row => row.title.trim() && row.priority);
    if (!bulkTodoRows.length || validRows.length !== bulkTodoRows.length) {
      setBulkTodoChecked(true);
      setBulkTodoError('Vui lòng nhập đầy đủ tên và mức độ ưu tiên cho từng công việc.');
      return;
    }
    setBulkTodoError('');
    setBulkTodoSaving(true);
    try {
      const basePos = todos.data?.length || 0;
      for (let i = 0; i < bulkTodoRows.length; i += 1) {
        const row = bulkTodoRows[i];
        await api.post(`/notes/${noteId}/todos`, {
          title: row.title.trim(),
          priority: Number(row.priority),
          dueDate: noteQuery.data?.hasRecurringReminder
            ? null
            : row.dueDate
              ? new Date(row.dueDate).toISOString()
              : null,
          position: basePos + i,
        });
      }
      queryClient.invalidateQueries({ queryKey: ['todos'] });
      queryClient.invalidateQueries({ queryKey: ['notes'] });
      queryClient.invalidateQueries({ queryKey: ['note', noteId] });
      setBulkTodoOpen(false);
      setBulkTodoRows([]);
      setBulkTodoEvidence(null);
      setBulkTodoChecked(false);
    } catch (error) {
      setBulkTodoError(extractApiError(error, 'Không thể lưu danh sách công việc.'));
    } finally {
      setBulkTodoSaving(false);
    }
  };

  const deleteTodo = async (todo: Todo) => {
    if (!window.confirm('Xóa công việc này?')) return;
    await api.delete(`/todos/${todo.id}`);
    queryClient.invalidateQueries({ queryKey: ['todos'] });
    queryClient.invalidateQueries({ queryKey: ['notes'] });
    queryClient.invalidateQueries({ queryKey: ['note', noteId] });
  };

  if (noteQuery.isLoading) return <div className="content"><Loading /></div>;
  if (noteQuery.isError || !noteQuery.data) return <div className="content"><ErrorBox onRetry={() => noteQuery.refetch()} /></div>;

  const note = form || noteQuery.data;
  const canEdit = noteQuery.data.canEdit === true || noteQuery.data.isOwner === true;
  const todoList = todos.data;
  const totalTodoCount = todoList ? todoList.length : (noteQuery.data?.totalTodoCount ?? 0);
  const completedTodoCount = todoList
    ? todoList.filter((item: Todo) => item.isCompleted).length
    : (noteQuery.data?.completedTodoCount ?? 0);

  return (
    <div className="content note-detail-v1">
      <PageHeader
        eyebrow=""
        title={note.title}
        action={
          <Button variant="ghost" onClick={() => navigate('/notes')}>
            Quay lại
          </Button>
        }
      />
      <div className="grid two-grid note-layout" style={{ alignItems: 'start' }}>
        <Card
          className={editing ? 'is-editing' : ''}
          style={{ borderColor: note.color || undefined, position: 'relative', paddingTop: 62 }}
        >
          {noteQuery.data.canManage && (
            <button
              className="icon-btn"
              style={{ position: 'absolute', top: 18, left: 18 }}
              onClick={() => setShareOpen(true)}
              aria-label="Chia sẻ"
            >
              <AssetIcon name="share.png" size={16} />
            </button>
          )}
          <div style={{ position: 'absolute', top: 18, right: 18, display: 'flex', gap: 8 }}>
            {!editing && canEdit && (
              <button
                className="icon-btn"
                onClick={() => {
                  setForm({ ...noteQuery.data });
                  setEditing(true);
                }}
                aria-label="Chỉnh sửa"
              >
                <AssetIcon name="edit.png" size={16} />
              </button>
            )}
            {!editing && (
              <button
                className="icon-btn"
                onClick={async () => {
                  const shared = !noteQuery.data.canManage;
                  if (
                    !window.confirm(
                      shared
                        ? 'Xóa ghi chú này khỏi danh sách của bạn?'
                        : 'Bạn có chắc muốn xóa ghi chú này?',
                    )
                  ) {
                    return;
                  }
                  await api.delete(`/notes/${noteId}${shared ? '/hide' : ''}`);
                  queryClient.invalidateQueries({ queryKey: ['notes'] });
                  navigate('/notes');
                }}
                aria-label={noteQuery.data.canManage ? 'Xóa' : 'Xóa khỏi danh sách'}
              >
                <AssetIcon name="delete.png" size={16} />
              </button>
            )}
          </div>
          {editing ? (
            <div id="ai-edit-note-card" className="form-grid">
              <VoiceEvidenceBanner
                handoff={noteEditEvidence}
                liveMissing={[
                  ...(!note.title.trim()
                    ? [{ field: 'noteTitle', label: 'Tiêu đề ghi chú', required: true, suggestion: 'Nhập tiêu đề ghi chú' }]
                    : []),
                  ...(!(note.content || '').trim()
                    ? [{ field: 'noteContent', label: 'Nội dung ghi chú', required: false, suggestion: 'Bổ sung nội dung ghi chú' }]
                    : []),
                ]}
                checked={noteEditChecked}
                onCheckMissing={() => {
                  setNoteEditChecked(true);
                  focusFirstMissingField('#ai-edit-note-card');
                }}
                onDismiss={() => {
                  setNoteEditEvidence(null);
                  setNoteEditChecked(false);
                }}
              />
              <label>
                <span className="label">Tiêu đề</span>
                <input
                  className={`input ${noteEditChecked && !note.title.trim() ? 'is-missing' : ''}`}
                  value={note.title}
                  onChange={event => setForm({ ...note, title: event.target.value })}
                />
              </label>
              <label>
                <span className="label">Nội dung</span>
                <textarea
                  className={`textarea ${noteEditChecked && !(note.content || '').trim() ? 'is-missing' : ''}`}
                  value={note.content || ''}
                  onChange={event => setForm({ ...note, content: event.target.value })}
                />
              </label>
              <label>
                <span className="label">Hết hạn (tùy chọn)</span>
                <input
                  className="input"
                  type="datetime-local"
                  value={toLocalDateTimeInput(note.expiresAt)}
                  onChange={event => setForm({ ...note, expiresAt: event.target.value || null })}
                />
              </label>
              <label>
                <span className="label">Màu ghi chú</span>
                <input
                  type="color"
                  value={note.color || '#C6FF3D'}
                  onChange={event => setForm({ ...note, color: event.target.value })}
                  style={{
                    width: 64,
                    height: 40,
                    padding: 3,
                    background: 'transparent',
                    border: '1px solid var(--border)',
                    borderRadius: 8,
                  }}
                />
              </label>
              {noteError && <div className="inline-error">{noteError}</div>}
              <div className="form-actions">
                <Button
                  variant="ghost"
                  onClick={() => {
                    setEditing(false);
                    setForm(null);
                    setNoteEditEvidence(null);
                    setNoteEditChecked(false);
                    setNoteError('');
                  }}
                >
                  Hủy
                </Button>
                <Button onClick={() => void saveNote()}>Lưu thay đổi</Button>
              </div>
            </div>
          ) : (
            <>
              <h2 className="h2" style={{ marginBottom: 18 }}>{note.title}</h2>
              {note.isExpired && (
                <span className="badge badge-danger" style={{ display: 'inline-flex', marginBottom: 12 }}>
                  Đã hết hạn
                </span>
              )}
              {/* Keep inline white-space style: globals.css matches div[style*="white-space"]. */}
              <div style={{ whiteSpace: 'pre-wrap', lineHeight: 1.8, color: '#ddd', minHeight: 180 }}>
                {note.content?.trim() || 'Chưa có nội dung.'}
              </div>
              <small className="muted" style={{ display: 'block', marginTop: 28 }}>
                Cập nhật {date(note.updatedAt)}
                {note.expiresAt ? ` · Hết hạn ${date(note.expiresAt)}` : ''}
              </small>
            </>
          )}
          <div
            id="ai-comment-composer"
            className="comment-composer"
            style={{ display: 'grid', gap: 8, marginTop: 24, paddingTop: 18, borderTop: '1px solid var(--border)' }}
          >
            <VoiceEvidenceBanner
              handoff={commentEvidence}
              liveMissing={
                !comment.trim()
                  ? [{ field: 'commentContent', label: 'Nội dung bình luận', required: true, suggestion: 'Nhập nội dung bình luận' }]
                  : []
              }
              checked={commentChecked}
              onCheckMissing={() => {
                setCommentChecked(true);
                focusFirstMissingField('#ai-comment-composer');
              }}
              onDismiss={() => {
                setCommentEvidence(null);
                setCommentChecked(false);
              }}
            />
            <div style={{ display: 'flex', gap: 8 }}>
              <input
                ref={commentInputRef}
                className={`input ${commentChecked && !comment.trim() ? 'is-missing' : ''}`}
                disabled={!noteQuery.data.canComment}
                placeholder={noteQuery.data.canComment ? 'Viết bình luận...' : 'Bạn không có quyền bình luận'}
                value={comment}
                onChange={event => setComment(event.target.value)}
                onKeyDown={event => {
                  if (event.key === 'Enter') void addComment();
                }}
              />
              <Button disabled={!noteQuery.data.canComment || !comment.trim()} onClick={() => void addComment()}>
                <MessageCircle size={15} />
              </Button>
            </div>
            {commentError && <div className="inline-error">{commentError}</div>}
          </div>
        </Card>
        <Card>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
            <h2 className="h2">Công việc</h2>
            <button className="icon-btn" disabled={!canEdit} onClick={() => openTodo()} aria-label="Thêm công việc">
              <AssetIcon name="add.png" size={17} />
            </button>
          </div>
          <TodoProgressBar
            completed={completedTodoCount}
            total={totalTodoCount}
            className="todo-progress-detail"
          />
          {todoToggleHint && (
            <div className="ai-form-checkbar" style={{ marginBottom: 12 }}>
              <div className="ai-form-checkbar-row">
                <span className="ai-form-checkbar-status is-ready">{todoToggleHint}</span>
                <button
                  type="button"
                  className="ai-check-dismiss"
                  onClick={() => {
                    setTodoToggleHint(null);
                    setHighlightedTodoIds([]);
                  }}
                  aria-label="Ẩn gợi ý"
                >
                  <X size={13} />
                </button>
              </div>
            </div>
          )}
          {todos.isLoading ? (
            <Loading />
          ) : todos.isError ? (
            <ErrorBox onRetry={() => todos.refetch()} />
          ) : sortedTodos.length ? (
            <div className="list">
              {sortedTodos.map((todo: Todo) => (
                <div
                  id={`todo-${todo.id}`}
                  className={`list-row ${highlightedTodoIds.includes(todo.id) ? 'ai-found-highlight' : ''}`}
                  key={todo.id}
                  style={{ opacity: todo.isCompleted ? 0.55 : 1 }}
                >
                  <button
                    className={`icon-btn ${todo.isCompleted ? 'badge-accent' : ''}`}
                    disabled={!canEdit}
                    onClick={() => void toggleTodo(todo)}
                    aria-label="Đánh dấu hoàn thành"
                  >
                    <AssetIcon name="tick.png" size={15} />
                  </button>
                  <div className="grow" style={{ textDecoration: todo.isCompleted ? 'line-through' : 'none' }}>
                    <strong>{todo.title}</strong>
                    <small className="muted" style={{ display: 'block' }}>
                      {priorityLabel(todo.priority)}
                      {todo.dueDate ? ` · Hạn ${date(todo.dueDate)}` : ''}
                    </small>
                  </div>
                  {!todo.isCompleted && (
                    <span className={`badge ${todo.priority >= 3 ? 'badge-danger' : 'badge-accent'}`}>
                      P{todo.priority}
                    </span>
                  )}
                  {canEdit && (
                    <button className="icon-btn" onClick={() => openTodo(todo)} aria-label="Sửa công việc">
                      <AssetIcon name="edit.png" size={14} />
                    </button>
                  )}
                  {canEdit && (
                    <button className="icon-btn" onClick={() => void deleteTodo(todo)} aria-label="Xóa công việc">
                      <AssetIcon name="delete.png" size={14} />
                    </button>
                  )}
                </div>
              ))}
            </div>
          ) : (
            <Empty title="Chưa có công việc">Bấm dấu cộng để thêm công việc.</Empty>
          )}
        </Card>
      </div>
      <Card style={{ marginTop: 16 }}>
        <h2 className="h2"><MessageCircle size={17} /> Bình luận</h2>
        <div className="list" style={{ marginTop: 14 }}>
          {comments.data?.map((item: Comment) => (
            <div className="list-row" id={`comment-${item.id}`} key={item.id}>
              <div className="avatar">{(item.fullName || item.username).slice(0, 1).toUpperCase()}</div>
              <div className="grow">
                {editingComment?.id === item.id ? (
                  <div style={{ display: 'flex', gap: 8 }}>
                    <input
                      className="input"
                      value={editingComment.content}
                      onChange={event => setEditingComment({ ...editingComment, content: event.target.value })}
                    />
                    <Button onClick={() => void saveComment()}>Lưu</Button>
                    <Button variant="ghost" onClick={() => setEditingComment(null)}>Hủy</Button>
                  </div>
                ) : (
                  <>
                    <strong>{item.fullName || item.username}</strong>
                    <p style={{ margin: '4px 0', color: '#ddd', whiteSpace: 'pre-wrap' }}>{item.content}</p>
                    <small className="muted">{date(item.createdAt)}</small>
                    {(item.canEdit || item.canDelete) && (
                      <div style={{ display: 'flex', gap: 6, marginTop: 8 }}>
                        {item.canEdit && (
                          <button
                            className="btn btn-ghost"
                            onClick={() => setEditingComment({ id: item.id, content: item.content })}
                          >
                            Sửa
                          </button>
                        )}
                        {item.canDelete && (
                          <button className="btn btn-danger" onClick={() => void deleteComment(item.id)}>
                            Xóa
                          </button>
                        )}
                      </div>
                    )}
                  </>
                )}
              </div>
            </div>
          ))}
        </div>
        {/* Keep trailing composer: globals.css hides .note-layout + .card > div:last-child; removing it would hide .list. */}
        <div style={{ display: 'flex', gap: 8, marginTop: 14 }}>
          <input
            className="input"
            disabled={!noteQuery.data.canComment}
            placeholder={noteQuery.data.canComment ? 'Viết bình luận...' : 'Bạn không có quyền bình luận'}
            value={comment}
            onChange={event => setComment(event.target.value)}
            onKeyDown={event => {
              if (event.key === 'Enter') void addComment();
            }}
          />
          <Button disabled={!noteQuery.data.canComment || !comment.trim()} onClick={() => void addComment()}>
            <MessageCircle size={15} />
          </Button>
        </div>
      </Card>
      {shareOpen && (
        <ShareDialog
          noteId={noteId!}
          shares={shares.data || []}
          initialDraft={shareDraft}
          evidence={shareEvidence}
          onDismissEvidence={() => setShareEvidence(null)}
          onClose={() => {
            setShareOpen(false);
            setShareDraft(null);
            setShareEvidence(null);
          }}
          onRefresh={() => queryClient.invalidateQueries({ queryKey: ['shares', noteId] })}
        />
      )}
      {todoDialog.open && (
        <Modal id="ai-todo-dialog" width="min(520px,calc(100% - 32px))">
          <div className="page-header" style={{ marginBottom: 18 }}>
            <h2 className="h2">{todoDialog.id ? 'Chỉnh sửa công việc' : 'Công việc mới'}</h2>
            <button className="icon-btn" onClick={closeTodoDialog}>
              <X size={16} />
            </button>
          </div>
          <VoiceEvidenceBanner
            handoff={todoEvidence}
            liveMissing={[
              ...(!todoForm.title.trim()
                ? [{ field: 'todoTitle', label: 'Tên công việc', required: true, suggestion: 'Nhập tên công việc cần làm' }]
                : []),
              ...(!todoForm.priority
                ? [{ field: 'todoPriority', label: 'Mức độ ưu tiên', required: true, suggestion: 'Chọn Thấp, Trung bình, Cao hoặc Khẩn cấp' }]
                : []),
              ...(!todoForm.dueDate && !note.hasRecurringReminder
                ? [{ field: 'todoDueDate', label: 'Hạn hoàn thành (tùy chọn)', required: false, suggestion: 'Chọn ngày giờ hạn hoàn thành' }]
                : []),
            ]}
            checked={todoChecked}
            onCheckMissing={() => {
              setTodoChecked(true);
              focusFirstMissingField('#ai-todo-dialog');
            }}
            onDismiss={() => {
              setTodoEvidence(null);
              setTodoChecked(false);
            }}
          />
          <form
            className="form-grid"
            onSubmit={event => {
              event.preventDefault();
              void saveTodo();
            }}
          >
            <label>
              <span className="label">Tên công việc</span>
              <input
                className={`input ${todoChecked && !todoForm.title.trim() ? 'is-missing' : ''}`}
                required
                value={todoForm.title}
                onChange={event => setTodoForm({ ...todoForm, title: event.target.value })}
              />
            </label>
            <label>
              <span className="label">Mức độ ưu tiên</span>
              <select
                className={`select ${todoChecked && !todoForm.priority ? 'is-missing' : ''}`}
                value={todoForm.priority}
                onChange={event => setTodoForm({ ...todoForm, priority: event.target.value })}
              >
                <option value="" disabled>-- Chọn mức độ ưu tiên --</option>
                <option value="4">Khẩn cấp</option>
                <option value="3">Cao</option>
                <option value="2">Trung bình</option>
                <option value="1">Thấp</option>
              </select>
            </label>
            <label>
              <span className="label"><CalendarDays size={14} /> Hạn hoàn thành</span>
              <input
                className={`input ${todoChecked && !todoForm.dueDate && !note.hasRecurringReminder ? 'is-missing' : ''}`}
                type="datetime-local"
                disabled={Boolean(note.hasRecurringReminder)}
                value={todoForm.dueDate}
                onChange={event => setTodoForm({ ...todoForm, dueDate: event.target.value })}
              />
              {note.hasRecurringReminder && (
                <small className="muted">Ghi chú định kỳ: công việc không có hạn riêng.</small>
              )}
            </label>
            {todoError && <div className="inline-error">{todoError}</div>}
            <div className="form-actions">
              <Button variant="ghost" type="button" onClick={closeTodoDialog}>
                Hủy
              </Button>
              <Button type="submit" disabled={!todoForm.title.trim() || !todoForm.priority}>
                Lưu công việc
              </Button>
            </div>
          </form>
        </Modal>
      )}
      {bulkTodoOpen && (
        <Modal id="ai-bulk-todo-dialog" width="min(760px,calc(100% - 32px))" maxHeight="88vh">
          <div className="page-header" style={{ marginBottom: 18 }}>
            <h2 className="h2">Thêm nhiều công việc ({bulkTodoRows.length})</h2>
            <button className="icon-btn" onClick={closeBulkTodoDialog}>
              <X size={16} />
            </button>
          </div>
          <VoiceEvidenceBanner
            handoff={bulkTodoEvidence}
            liveMissing={[
              ...(bulkTodoRows.some(row => !row.title.trim())
                ? [{ field: 'todoTitle', label: 'Tên công việc còn trống', required: true, suggestion: 'Điền tên cho từng dòng công việc' }]
                : []),
              ...(bulkTodoRows.some(row => !row.priority)
                ? [{ field: 'todoPriority', label: 'Mức độ ưu tiên chưa chọn', required: true, suggestion: 'Chọn Thấp, Trung bình, Cao hoặc Khẩn cấp cho từng dòng' }]
                : []),
              ...(!note.hasRecurringReminder && bulkTodoRows.some(row => !row.dueDate)
                ? [{ field: 'todoDueDate', label: 'Hạn hoàn thành (tùy chọn)', required: false, suggestion: 'Có thể đặt hạn hoàn thành riêng cho từng công việc' }]
                : []),
            ]}
            checked={bulkTodoChecked}
            onCheckMissing={() => {
              setBulkTodoChecked(true);
              focusFirstMissingField('#ai-bulk-todo-dialog');
            }}
            onDismiss={() => {
              setBulkTodoEvidence(null);
              setBulkTodoChecked(false);
            }}
          />
          <form
            className="form-grid"
            onSubmit={event => {
              event.preventDefault();
              void saveBulkTodos();
            }}
          >
            <div className="ai-bulk-todo-list">
              {bulkTodoRows.map((row, index) => (
                <div className="ai-bulk-todo-row" key={index}>
                  <span className="badge">#{index + 1}</span>
                  <input
                    className={`input ${bulkTodoChecked && !row.title.trim() ? 'is-missing' : ''}`}
                    placeholder="Tên công việc..."
                    value={row.title}
                    onChange={event =>
                      setBulkTodoRows(prev =>
                        prev.map((item, idx) => (idx === index ? { ...item, title: event.target.value } : item)),
                      )
                    }
                  />
                  <select
                    className={`select ${bulkTodoChecked && !row.priority ? 'is-missing' : ''}`}
                    value={row.priority}
                    onChange={event =>
                      setBulkTodoRows(prev =>
                        prev.map((item, idx) => (idx === index ? { ...item, priority: event.target.value } : item)),
                      )
                    }
                  >
                    <option value="" disabled>-- Ưu tiên --</option>
                    <option value="4">Khẩn cấp</option>
                    <option value="3">Cao</option>
                    <option value="2">Trung bình</option>
                    <option value="1">Thấp</option>
                  </select>
                  <input
                    className={`input ${bulkTodoChecked && !row.dueDate && !note.hasRecurringReminder ? 'is-missing' : ''}`}
                    type="datetime-local"
                    disabled={Boolean(note.hasRecurringReminder)}
                    value={row.dueDate}
                    onChange={event =>
                      setBulkTodoRows(prev =>
                        prev.map((item, idx) => (idx === index ? { ...item, dueDate: event.target.value } : item)),
                      )
                    }
                  />
                  <button
                    type="button"
                    className="icon-btn"
                    disabled={bulkTodoRows.length <= 1}
                    onClick={() => setBulkTodoRows(prev => prev.filter((_, idx) => idx !== index))}
                    aria-label="Xóa dòng"
                  >
                    <Trash2 size={14} />
                  </button>
                </div>
              ))}
            </div>
            {note.hasRecurringReminder && (
              <small className="muted">Ghi chú định kỳ: công việc không có hạn riêng.</small>
            )}
            {bulkTodoError && <div className="inline-error">{bulkTodoError}</div>}
            <div className="form-actions" style={{ justifyContent: 'space-between' }}>
              <Button
                variant="ghost"
                type="button"
                onClick={() => setBulkTodoRows(prev => [...prev, { title: '', priority: '', dueDate: '' }])}
              >
                <Plus size={14} /> Thêm dòng
              </Button>
              <div style={{ display: 'flex', gap: 10 }}>
                <Button variant="ghost" type="button" onClick={closeBulkTodoDialog}>
                  Hủy
                </Button>
                <Button
                  type="submit"
                  disabled={
                    bulkTodoSaving ||
                    !bulkTodoRows.length ||
                    bulkTodoRows.some(row => !row.title.trim() || !row.priority)
                  }
                >
                  {bulkTodoSaving ? 'Đang lưu...' : `Lưu tất cả (${bulkTodoRows.length})`}
                </Button>
              </div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
}

export function TrashPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const query = useQuery({
    queryKey: ['trash'],
    queryFn: async () => unwrapList<Note>((await api.get<any>('/notes/trash')).data),
  });
  const queryClient = useQueryClient();
  const [highlightedTrashId, setHighlightedTrashId] = useState<string | null>(null);
  const [restoreHintName, setRestoreHintName] = useState<string | null>(null);

  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    if (!aiDraft || aiDraft.intent !== 'restore_note') return;
    const targetId = aiDraft.draft.targetId ?? null;
    if (targetId) {
      setHighlightedTrashId(targetId);
      setRestoreHintName(aiDraft.draft.targetName ?? aiDraft.draft.searchQuery ?? null);
      window.setTimeout(() => {
        document.getElementById(`trash-note-${targetId}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
      }, 160);
    }
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);

  return (
    <div className="content trash-v1">
      <PageHeader eyebrow="" title="Thùng rác" />
      {restoreHintName && (
        <div className="ai-form-checkbar" style={{ marginBottom: 12 }}>
          <div className="ai-form-checkbar-row">
            <div className="ai-form-checkbar-meta">
              <span className="ai-form-checkbar-tag">Nháp AI</span>
              <span className="ai-form-checkbar-status is-ready">
                Bấm nút Khôi phục ở ghi chú “{restoreHintName}” bên dưới để tự xác nhận.
              </span>
            </div>
            <button
              type="button"
              className="ai-check-dismiss"
              onClick={() => {
                setRestoreHintName(null);
                setHighlightedTrashId(null);
              }}
              aria-label="Ẩn gợi ý"
            >
              <X size={13} />
            </button>
          </div>
        </div>
      )}
      <Card className="trash-card">
        {query.isLoading ? (
          <Loading />
        ) : query.isError ? (
          <ErrorBox onRetry={() => query.refetch()} />
        ) : query.data?.length ? (
          <div className="list">
            {query.data.map((note: Note, index: number) => (
              <div
                id={`trash-note-${note.id}`}
                className={`list-row trash-row ${highlightedTrashId === note.id ? 'ai-found-highlight' : ''}`}
                style={{ animationDelay: `${Math.min(index, 8) * 55}ms` }}
                key={note.id}
              >
                <Trash2 className="danger" size={18} />
                <div className="grow">
                  <strong>{note.title}</strong>
                  <small className="muted" style={{ display: 'block' }}>
                    Cập nhật {date(note.updatedAt)}
                  </small>
                </div>
                <Button
                  onClick={async () => {
                    await api.post(`/notes/${note.id}/restore`);
                    queryClient.invalidateQueries({ queryKey: ['trash'] });
                    queryClient.invalidateQueries({ queryKey: ['notes'] });
                    setRestoreHintName(null);
                    setHighlightedTrashId(null);
                  }}
                >
                  <RotateCcw size={15} /> Khôi phục
                </Button>
                <Button
                  variant="danger"
                  onClick={async () => {
                    if (!window.confirm('Xóa vĩnh viễn ghi chú này? Hành động này không thể hoàn tác.')) return;
                    await api.delete(`/notes/${note.id}/permanent`);
                    queryClient.invalidateQueries({ queryKey: ['trash'] });
                    queryClient.invalidateQueries({ queryKey: ['notes'] });
                  }}
                >
                  <Trash2 size={15} /> Xóa vĩnh viễn
                </Button>
              </div>
            ))}
          </div>
        ) : (
          <Empty title="Thùng rác trống" />
        )}
      </Card>
    </div>
  );
}
