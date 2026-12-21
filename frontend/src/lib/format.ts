const DATE_TIME_FORMATTER = new Intl.DateTimeFormat('vi-VN', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

export const money = (value: number, currency = 'VND') =>
  new Intl.NumberFormat('vi-VN', {
    style: 'currency',
    currency,
    maximumFractionDigits: 0,
  }).format(value);

export const date = (value?: string | null) =>
  value ? DATE_TIME_FORMATTER.format(new Date(value)) : '—';

export const dateTime = date;

export const initials = (name?: string | null) =>
  (name || 'SN')
    .split(' ')
    .map((part) => part[0])
    .slice(-2)
    .join('')
    .toUpperCase();

export const priorityLabel = (priority: number): string =>
  priority === 4
    ? 'Khẩn cấp'
    : priority === 3
      ? 'Cao'
      : priority === 2
        ? 'Trung bình'
        : 'Thấp';

export const unwrapData = <T>(responseData: T | { data: T }): T =>
  (responseData && typeof responseData === 'object' && 'data' in responseData
    ? (responseData as { data: T }).data
    : responseData) as T;

export const unwrapList = <T>(responseData: unknown): T[] => {
  if (Array.isArray(responseData)) return responseData as T[];
  const obj = responseData as { data?: unknown; items?: unknown } | null | undefined;
  if (Array.isArray(obj?.data)) return obj.data as T[];
  if (Array.isArray(obj?.items)) return obj.items as T[];
  return [];
};

export const extractApiError = (
  error: any,
  fallback = 'Thao tác thất bại, vui lòng kiểm tra lại dữ liệu.',
) => {
  const data = error?.response?.data;
  if (!data) return fallback;
  if (typeof data.detail === 'string' && data.detail.trim()) return data.detail;
  if (typeof data.message === 'string' && data.message.trim()) return data.message;
  if (data.errors && typeof data.errors === 'object') {
    const first = Object.values(data.errors)
      .flat()
      .find((v): v is string => typeof v === 'string' && v.trim().length > 0);
    if (first) return first;
  }
  return fallback;
};
