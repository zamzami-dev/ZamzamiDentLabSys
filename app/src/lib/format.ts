/**
 * Locale-aware formatting helpers.
 *
 * The product decision is: Latin digits everywhere, `dd/MM/yyyy` dates, and a
 * single lab-level currency. Keeping the formatting in one module avoids the
 * mix of `$`, `toFixed`, `toLocaleString()` and raw ISO strings that used to be
 * scattered across the pages.
 */

export const CURRENCY_STORAGE_KEY = 'dentallab.currency';
export const DEFAULT_CURRENCY = 'SAR';

export const SUPPORTED_CURRENCIES = [
  { code: 'SAR', en: 'Saudi Riyal', ar: 'ريال سعودي' },
  { code: 'USD', en: 'US Dollar', ar: 'دولار أمريكي' },
  { code: 'EUR', en: 'Euro', ar: 'يورو' },
  { code: 'AED', en: 'UAE Dirham', ar: 'درهم إماراتي' },
  { code: 'KWD', en: 'Kuwaiti Dinar', ar: 'دينار كويتي' },
  { code: 'QAR', en: 'Qatari Riyal', ar: 'ريال قطري' },
  { code: 'BHD', en: 'Bahraini Dinar', ar: 'دينار بحريني' },
  { code: 'OMR', en: 'Omani Rial', ar: 'ريال عماني' },
  { code: 'EGP', en: 'Egyptian Pound', ar: 'جنيه مصري' },
  { code: 'JOD', en: 'Jordanian Dinar', ar: 'دينار أردني' },
  { code: 'GBP', en: 'British Pound', ar: 'جنيه إسترليني' },
] as const;

export type CurrencyCode = (typeof SUPPORTED_CURRENCIES)[number]['code'];

const BIDI_MARKS = /[\u061c\u200e\u200f\u202a-\u202e\u2066-\u2069]/g;

/** `ar-EG` gives Arabic currency names while `nu-latn` keeps Latin digits. */
export function localeFor(language?: string): string {
  return language?.toLowerCase().startsWith('ar') ? 'ar-EG-u-nu-latn' : 'en-US';
}

export function isMissingNumber(value: unknown): boolean {
  if (value === null || value === undefined || value === '') return true;
  return typeof value === 'number' && Number.isNaN(value);
}

export function formatNumber(
  value: number | string | null | undefined,
  language?: string,
  options?: Intl.NumberFormatOptions,
): string {
  if (isMissingNumber(value)) return '—';
  const numeric = Number(value);
  if (Number.isNaN(numeric)) return '—';
  return new Intl.NumberFormat(localeFor(language), {
    maximumFractionDigits: 2,
    ...options,
  })
    .format(numeric)
    .replace(BIDI_MARKS, '');
}

export function formatMoney(
  value: number | string | null | undefined,
  language?: string,
  currency: string = DEFAULT_CURRENCY,
): string {
  if (isMissingNumber(value)) return '—';
  const numeric = Number(value);
  if (Number.isNaN(numeric)) return '—';

  const code = (currency || DEFAULT_CURRENCY).toUpperCase();
  try {
    return new Intl.NumberFormat(localeFor(language), {
      style: 'currency',
      currency: code,
      currencyDisplay: 'narrowSymbol',
    })
      .format(numeric)
      .replace(BIDI_MARKS, '')
      .trim();
  } catch {
    // Unknown currency codes must never break a financial table.
    return `${formatNumber(numeric, language, {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })} ${code}`;
  }
}

const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})/;
const ISO_DATE_TIME = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})/;

function pad2(value: number): string {
  return String(value).padStart(2, '0');
}

/** Reads the calendar date from an ISO string without timezone shifts. */
function isoDateParts(value: string): [string, string, string] | null {
  const match = ISO_DATE.exec(value);
  if (!match) return null;
  return [match[1], match[2], match[3]];
}

/** `dd/MM/yyyy` for both languages; the language only affects fallbacks. */
export function formatDate(
  value: string | Date | null | undefined,
  _language?: string,
): string {
  if (!value) return '—';

  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return '—';
    return `${pad2(value.getDate())}/${pad2(value.getMonth() + 1)}/${value.getFullYear()}`;
  }

  const text = String(value).trim();
  if (!text) return '—';

  const parts = isoDateParts(text);
  if (parts) return `${parts[2]}/${parts[1]}/${parts[0]}`;

  const parsed = new Date(text);
  if (Number.isNaN(parsed.getTime())) return text;
  return `${pad2(parsed.getDate())}/${pad2(parsed.getMonth() + 1)}/${parsed.getFullYear()}`;
}

/** `dd/MM/yyyy HH:mm` for notifications, logs and audit rows. */
export function formatDateTime(
  value: string | Date | null | undefined,
  _language?: string,
): string {
  if (!value) return '—';

  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return '—';
    return `${formatDate(value)} ${pad2(value.getHours())}:${pad2(value.getMinutes())}`;
  }

  const text = String(value).trim();
  if (!text) return '—';

  const match = ISO_DATE_TIME.exec(text);
  if (match) {
    return `${match[3]}/${match[2]}/${match[1]} ${match[4]}:${match[5]}`;
  }
  return formatDate(text);
}

/** Long month label for charts and period selectors. */
export function formatMonth(
  year: number,
  month: number,
  language?: string,
  style: 'long' | 'short' = 'long',
): string {
  const date = new Date(year, Math.max(0, month - 1), 1);
  const label = new Intl.DateTimeFormat(localeFor(language), {
    month: style,
    year: 'numeric',
    numberingSystem: 'latn',
  }).format(date);
  return label.replace(BIDI_MARKS, '');
}

export function formatMonthName(
  month: number,
  language?: string,
  style: 'long' | 'short' = 'long',
): string {
  const date = new Date(2020, Math.max(0, month - 1), 1);
  const label = new Intl.DateTimeFormat(localeFor(language), {
    month: style,
    numberingSystem: 'latn',
  }).format(date);
  return label.replace(BIDI_MARKS, '');
}

/** Inclusive date-range guard used by filters. */
export function isDateInRange(
  value: string | null | undefined,
  from?: string,
  to?: string,
): boolean {
  if (!value) return !from && !to;
  const date = String(value).slice(0, 10);
  if (from && date < from) return false;
  if (to && date > to) return false;
  return true;
}
