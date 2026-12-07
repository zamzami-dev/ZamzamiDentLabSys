import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { useCurrency } from '@/contexts/CurrencyContext';
import {
  formatDate,
  formatDateTime,
  formatMoney,
  formatMonth,
  formatMonthName,
  formatNumber,
} from '@/lib/format';

/**
 * Returns formatters bound to the active UI language and lab currency.
 * Using a hook (instead of importing the functions directly) makes components
 * re-render when either the language or the currency changes.
 */
export function useFormat() {
  const { i18n } = useTranslation();
  const { currency } = useCurrency();
  const language = i18n.resolvedLanguage || i18n.language || 'en';

  return useMemo(
    () => ({
      language,
      currency,
      money: (value: number | string | null | undefined) => formatMoney(value, language, currency),
      number: (value: number | string | null | undefined, options?: Intl.NumberFormatOptions) =>
        formatNumber(value, language, options),
      date: (value: string | Date | null | undefined) => formatDate(value, language),
      dateTime: (value: string | Date | null | undefined) => formatDateTime(value, language),
      month: (year: number, month: number, style: 'long' | 'short' = 'long') =>
        formatMonth(year, month, language, style),
      monthName: (month: number, style: 'long' | 'short' = 'long') =>
        formatMonthName(month, language, style),
    }),
    [language, currency],
  );
}
