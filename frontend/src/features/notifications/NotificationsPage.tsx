import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, Check } from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { api } from '../../lib/apiClient';
import type { Notification } from '../../lib/types';
import { date, unwrapList } from '../../lib/format';
import { Button, Card, Empty, ErrorBox, Loading, PageHeader } from '../../components/ui';
import type { AiDraftHandoffState } from '../ai-agent/types';

const NOTIFICATION_TITLES: Record<string, string> = {
  'New comment': 'Bình luận mới',
  'Note shared with you': 'Ghi chú được chia sẻ',
  'Note permission changed': 'Quyền ghi chú đã thay đổi',
  'Note access revoked': 'Đã thu hồi quyền truy cập',
};

const NOTIFICATION_MESSAGES: Record<string, string> = {
  'Someone shared a note with you.': 'Một người dùng đã chia sẻ ghi chú với bạn.',
  'Your permission for a shared note has been changed.': 'Quyền truy cập ghi chú được chia sẻ của bạn đã thay đổi.',
  'Your access to a shared note has been revoked.': 'Quyền truy cập ghi chú được chia sẻ của bạn đã bị thu hồi.',
};

const notificationTitle = (title?: string) =>
  (title && NOTIFICATION_TITLES[title]) || title || 'Thông báo mới';

const notificationMessage = (message?: string) => {
  if (!message) return 'Bạn có một cập nhật mới trong SharedNote.';
  const comment = message.match(/^(.+) commented on your note\.$/);
  if (comment) return `${comment[1]} đã bình luận trên ghi chú của bạn.`;
  return NOTIFICATION_MESSAGES[message] || message;
};

export function NotificationsPage() {
  const queryClient = useQueryClient();
  const location = useLocation();
  const navigate = useNavigate();
  const [highlightedId, setHighlightedId] = useState<string | null>(null);
  const query = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => {
      const response = await api.get<any>('/notifications');
      return unwrapList<Notification>(response.data);
    },
  });
  useEffect(() => {
    const aiDraft = (location.state as { aiDraft?: AiDraftHandoffState } | null)?.aiDraft;
    const targetId = aiDraft?.draft?.notificationId ?? null;
    if (!targetId) return;
    setHighlightedId(targetId);
    window.setTimeout(() => {
      document.getElementById(`notification-${targetId}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }, 180);
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [location.pathname, location.search, location.state, navigate]);
  const read = useMutation({
    mutationFn: (id: string) => api.patch(`/notifications/${id}/read`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
      queryClient.invalidateQueries({ queryKey: ['notifications', 'unread-count'] });
    },
  });
  const openNotification = async (notification: Notification) => {
    if (!notification.isRead) await read.mutateAsync(notification.id);
    if (notification.noteId) {
      const suffix = notification.commentId ? `?comment=${notification.commentId}` : '';
      navigate(`/notes/${notification.noteId}${suffix}`);
    }
  };

  return (
    <div className="content notifications-v1">
      <PageHeader eyebrow="" title="Thông báo" />
      {query.isLoading ? <Loading /> : query.isError ? <ErrorBox onRetry={() => query.refetch()} /> : query.data?.length ? (
        <div className="notifications-list">
          {query.data.map((notification: Notification, index: number) => (
            <Card key={notification.id} id={`notification-${notification.id}`} className={`interactive notification-card ${notification.noteId ? 'is-clickable' : ''} ${highlightedId === notification.id ? 'ai-found-highlight' : ''}`} onClick={() => void openNotification(notification)} style={{ opacity: notification.isRead ? 0.65 : 1, animationDelay: `${Math.min(index, 8) * 55}ms` }}>
              <div className="notification-content">
                <span className="avatar notification-icon"><Bell size={17} /></span>
                <div className="grow">
                  <strong>{notificationTitle(notification.title)}</strong>
                  <p className="muted notification-message">{notificationMessage(notification.message)}</p>
                  <small className="muted">{date(notification.createdAt)}</small>
                </div>
                {!notification.isRead && <Button variant="ghost" onClick={(event) => { event.stopPropagation(); read.mutate(notification.id); }}><Check size={15} /> Đánh dấu đã đọc</Button>}
              </div>
            </Card>
          ))}
        </div>
      ) : <Card><Empty title="Chưa có thông báo" /></Card>}
    </div>
  );
}
