export function toText(value: unknown): string {
  if (value === null || value === undefined) return '';
  return String(value);
}

export function escapeHtml(value: unknown): string {
  return toText(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function escapeExcelHeader(value: unknown): string {
  // Excel header/footer control codes start with '&'. Escape literal ampersands.
  return toText(value).replace(/&/g, '&&');
}

export function formatMoney(value: unknown, language: string): string {
  const number = typeof value === 'number' ? value : Number(value);
  if (!Number.isFinite(number)) return toText(value);
  return new Intl.NumberFormat(language === 'ar' ? 'ar-EG' : 'en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(number);
}

export function formatDateTime(value: Date = new Date(), language = 'ar'): string {
  return new Intl.DateTimeFormat(language === 'ar' ? 'ar-EG' : 'en-GB', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  }).format(value);
}

export function resolveAssetUrl(url?: string | null): string | null {
  if (!url) return null;
  if (/^(https?:|data:|blob:)/i.test(url)) return url;

  const base = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5001/api';
  try {
    const apiUrl = new URL(base, window.location.href);
    // Uploaded files are served from the API root (e.g. /uploads/labs/logo.png),
    // not from under the /api prefix. Keep any reverse-proxy path prefix so
    // relative API bases such as "/api" or "/lab/api" resolve correctly.
    const prefix = apiUrl.pathname.replace(/\/api\/?$/i, '').replace(/\/$/, '');
    const assetPath = url.startsWith('/') ? url : `/${url}`;
    return new URL(`${prefix}${assetPath}`, apiUrl.origin).href;
  } catch {
    return url;
  }
}

export function downloadBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 5_000);
}

export function safeFileName(name: string, fallback = 'document'): string {
  const cleaned = toText(name)
    .replace(/[\\/:*?"<>|]+/g, '-')
    .replace(/\s+/g, '-')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '');
  return cleaned || fallback;
}

export function todayStamp(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}-${pad(now.getHours())}${pad(now.getMinutes())}`;
}
