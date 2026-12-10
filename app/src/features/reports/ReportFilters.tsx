import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';

export interface ReportFiltersProps {
  from?: string;
  to?: string;
  onFromChange?: (value: string) => void;
  onToChange?: (value: string) => void;
  groupBy?: string;
  onGroupByChange?: (value: string) => void;
  groupByOptions?: string[];
  extra?: ReactNode;
  exportNode?: ReactNode;
}

/** Shared date/grouping filter bar used by every report tab. */
export function ReportFilters({
  from,
  to,
  onFromChange,
  onToChange,
  groupBy,
  onGroupByChange,
  groupByOptions = ['day', 'week', 'month', 'year'],
  extra,
  exportNode,
}: ReportFiltersProps) {
  const { t } = useTranslation();

  return (
    <div className="flex flex-wrap items-end gap-3">
      {from !== undefined && onFromChange && (
        <div className="space-y-1">
          <Label htmlFor="report-from">{t('reports.from')}</Label>
          <Input
            id="report-from"
            type="date"
            value={from}
            onChange={(e) => onFromChange(e.target.value)}
          />
        </div>
      )}
      {to !== undefined && onToChange && (
        <div className="space-y-1">
          <Label htmlFor="report-to">{t('reports.to')}</Label>
          <Input
            id="report-to"
            type="date"
            value={to}
            onChange={(e) => onToChange(e.target.value)}
          />
        </div>
      )}
      {groupBy !== undefined && onGroupByChange && (
        <div className="space-y-1">
          <Label htmlFor="report-group">{t('reports.groupBy')}</Label>
          <select
            id="report-group"
            value={groupBy}
            onChange={(e) => onGroupByChange(e.target.value)}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          >
            {groupByOptions.map((option) => (
              <option key={option} value={option}>
                {t(`reports.groupByOptions.${option}`)}
              </option>
            ))}
          </select>
        </div>
      )}
      {extra}
      {exportNode && <div className="ms-auto">{exportNode}</div>}
    </div>
  );
}
