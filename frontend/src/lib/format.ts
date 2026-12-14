export const money = (value: number, currency = 'VND') => new Intl.NumberFormat('vi-VN', { style: 'currency', currency, maximumFractionDigits: 0 }).format(value);
export const date = (value?: string | null) => value ? new Intl.DateTimeFormat('vi-VN', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }).format(new Date(value)) : '—';
export const dateTime = (value?: string | null) => value ? new Intl.DateTimeFormat('vi-VN', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }).format(new Date(value)) : '—';
export const initials = (name?: string | null) => (name || 'SN').split(' ').map(x => x[0]).slice(-2).join('').toUpperCase();
export const extractApiError = (error: any, fallback = 'Thao tác thất bại, vui lòng kiểm tra lại dữ liệu.') => {
  const data = error?.response?.data;
  if (!data) return fallback;
  if (typeof data.detail === 'string' && data.detail.trim()) return data.detail;
  if (typeof data.message === 'string' && data.message.trim()) return data.message;
  if (data.errors && typeof data.errors === 'object') {
    const first = Object.values(data.errors).flat().find((v): v is string => typeof v === 'string' && v.trim().length > 0);
    if (first) return first;
  }
  return fallback;
};
