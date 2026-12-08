import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  ClipboardList,
  Eye,
  FilterX,
  History,
  RefreshCw,
  Search,
  ShieldCheck,
} from 'lucide-react';
import { auditLogsService } from '@/api/services';
import type { AuditLogAction, AuditLogDto, AuditLogQuery } from '@/api/types';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { EmptyState, ErrorState, LoadingState } from '@/components/common/AsyncState';
import { FilterBar, FilterField, filterControlClass } from '@/components/common/FilterBar';
import { Pagination } from '@/components/common/Pagination';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';

const ACTIONS: AuditLogAction[] = ['INSERT', 'UPDATE', 'DELETE'];
const PAGE_SIZE_OPTIONS = [10, 25, 50, 100];

interface FilterState {
  search: string;
  tableName: string;
  action: AuditLogAction | '';
  recordID: string;
  from: string;
  to: string;
}

const EMPTY_FILTERS: FilterState = {
  search: '',
  tableName: '',
  action: '',
  recordID: '',
  from: '',
  to: '',
};

function startOfDayIso(value: string): string | undefined {
  if (!value) return undefined;
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime()) ? undefined : date.toISOString();
}

function endOfDayIso(value: string): string | undefined {
  if (!value) return undefined;
  const date = new Date(`${value}T23:59:59.999`);
  return Number.isNaN(date.getTime()) ? undefined : date.toISOString();
}

function parseDateTime(value: string | null | undefined): Date | null {
  if (!value) return null;
  const hasTimeZone = /(?:Z|[+-]\d{2}:\d{2})$/i.test(value);
  const date = new Date(hasTimeZone ? value : `${value}Z`);
  return Number.isNaN(date.getTime()) ? null : date;
}

function formatDateTime(value: string | null | undefined, language: string): string {
  const date = parseDateTime(value);
  if (!date) return value || '—';
  return date.toLocaleString(language, {
    dateStyle: 'medium',
    timeStyle: 'short',
  });
}

function formatUtc(value: string | null | undefined): string {
  const date = parseDateTime(value);
  return date ? `${date.toISOString()} (UTC)` : '';
}

function parsePayload(value: string | null | undefined): Record<string, unknown> {
  if (!value?.trim()) return {};
  try {
    const parsed: unknown = JSON.parse(value);
    if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
      return parsed as Record<string, unknown>;
    }
    return { value: parsed };
  } catch {
    return { value };
  }
}

function renderValue(value: unknown, present: boolean): string {
  if (!present) return '—';
  if (value === undefined) return '—';
  if (value === null) return 'null';
  if (typeof value === 'string') return value || '""';
  if (typeof value === 'number' || typeof value === 'boolean') return String(value);
  try {
    return JSON.stringify(value, null, 2) ?? String(value);
  } catch {
    return String(value);
  }
}

interface DiffRow {
  field: string;
  oldValue?: unknown;
  newValue?: unknown;
  hasOld: boolean;
  hasNew: boolean;
}

function getDiffRows(log: AuditLogDto): DiffRow[] {
  const oldPayload = parsePayload(log.oldValues);
  const newPayload = parsePayload(log.newValues);
  const fields = Array.from(new Set([...Object.keys(oldPayload), ...Object.keys(newPayload)])).sort();

  return fields.map((field) => ({
    field,
    oldValue: oldPayload[field],
    newValue: newPayload[field],
    hasOld: Object.prototype.hasOwnProperty.call(oldPayload, field),
    hasNew: Object.prototype.hasOwnProperty.call(newPayload, field),
  }));
}

function changedFields(log: AuditLogDto): string[] {
  return getDiffRows(log).map((row) => row.field);
}

function actionVariant(action: string): 'default' | 'destructive' | 'secondary' | 'outline' {
  if (action === 'INSERT') return 'default';
  if (action === 'DELETE') return 'destructive';
  if (action === 'UPDATE') return 'secondary';
  return 'outline';
}

function ActionBadge({ action }: { action: string }) {
  const { t } = useTranslation();
  return (
    <Badge variant={actionVariant(action)}>
      {t(`auditLogs.actions.${action}`, { defaultValue: action })}
    </Badge>
  );
}

function AuditLogDetailDialog({
  log,
  language,
  onClose,
}: {
  log: AuditLogDto | null;
  language: string;
  onClose: () => void;
}) {
  const { t } = useTranslation();
  const rows = useMemo(() => (log ? getDiffRows(log) : []), [log]);

  return (
    <Dialog open={Boolean(log)} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[90vh] max-w-5xl overflow-y-auto">
        {log && (
          <>
            <DialogHeader>
              <DialogTitle className="flex items-center gap-2">
                <History className="h-5 w-5 text-primary" />
                {t('auditLogs.detailTitle')}
              </DialogTitle>
              <DialogDescription>
                {log.tableName} · {t('auditLogs.recordID')} {log.recordID} · {t('auditLogs.logID')} {log.logID}
              </DialogDescription>
            </DialogHeader>

            <div className="grid grid-cols-1 gap-3 rounded-lg border border-border bg-muted/30 p-4 sm:grid-cols-2 lg:grid-cols-4">
              <div>
                <p className="text-xs text-muted-foreground">{t('auditLogs.changedAt')}</p>
                <p className="mt-1 text-sm" title={formatUtc(log.changedAt)}>
                  {formatDateTime(log.changedAt, language)}
                </p>
              </div>
              <div>
                <p className="text-xs text-muted-foreground">{t('auditLogs.action')}</p>
                <div className="mt-1"><ActionBadge action={log.action} /></div>
              </div>
              <div>
                <p className="text-xs text-muted-foreground">{t('auditLogs.changedBy')}</p>
                <p className="mt-1 break-words text-sm">
                  {log.changedByUserName || log.changedByUserID || t('auditLogs.system')}
                </p>
              </div>
              <div>
                <p className="text-xs text-muted-foreground">{t('auditLogs.labID')}</p>
                <p className="mt-1 text-sm">{log.labID}</p>
              </div>
            </div>

            <div className="flex items-start gap-2 rounded-lg border border-amber-500/30 bg-amber-500/5 p-3 text-xs text-muted-foreground">
              <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0 text-amber-600" />
              <span>{t('auditLogs.sensitiveValuesNotice')}</span>
            </div>

            {rows.length === 0 ? (
              <EmptyState message={t('auditLogs.noChangedFields')} />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('auditLogs.field')}</TableHead>
                      <TableHead>{t('auditLogs.oldValue')}</TableHead>
                      <TableHead>{t('auditLogs.newValue')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((row) => (
                      <TableRow key={row.field} className="align-top hover:bg-transparent">
                        <TableCell className="min-w-32 font-mono text-xs font-medium">{row.field}</TableCell>
                        <TableCell className="min-w-44 whitespace-normal">
                          <pre className="max-w-md whitespace-pre-wrap break-words font-mono text-xs text-muted-foreground">
                            {renderValue(row.oldValue, row.hasOld)}
                          </pre>
                        </TableCell>
                        <TableCell className="min-w-44 whitespace-normal">
                          <pre className="max-w-md whitespace-pre-wrap break-words font-mono text-xs">
                            {renderValue(row.newValue, row.hasNew)}
                          </pre>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            )}

            <details className="rounded-lg border border-border p-3">
              <summary className="cursor-pointer text-sm font-medium">{t('auditLogs.rawPayload')}</summary>
              <div className="mt-3 grid grid-cols-1 gap-3 lg:grid-cols-2">
                <div>
                  <p className="mb-1 text-xs font-medium text-muted-foreground">{t('auditLogs.oldValue')}</p>
                  <pre className="max-h-72 overflow-auto whitespace-pre-wrap break-words rounded-md bg-muted p-3 font-mono text-xs">
                    {log.oldValues || EmptyJsonObject}
                  </pre>
                </div>
                <div>
                  <p className="mb-1 text-xs font-medium text-muted-foreground">{t('auditLogs.newValue')}</p>
                  <pre className="max-h-72 overflow-auto whitespace-pre-wrap break-words rounded-md bg-muted p-3 font-mono text-xs">
                    {log.newValues || EmptyJsonObject}
                  </pre>
                </div>
              </div>
            </details>

            <DialogFooter>
              <Button type="button" variant="outline" onClick={onClose}>{t('common.close')}</Button>
            </DialogFooter>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
}

const EmptyJsonObject = '{}';

export default function AuditLogs() {
  const { t } = useTranslation();
  const { language } = useLanguage();
  const [draftFilters, setDraftFilters] = useState<FilterState>(EMPTY_FILTERS);
  const [appliedFilters, setAppliedFilters] = useState<FilterState>(EMPTY_FILTERS);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [selectedLog, setSelectedLog] = useState<AuditLogDto | null>(null);

  const queryParams = useMemo<AuditLogQuery>(() => {
    const recordID = appliedFilters.recordID ? Number(appliedFilters.recordID) : undefined;
    return {
      page,
      pageSize,
      search: appliedFilters.search.trim() || undefined,
      tableName: appliedFilters.tableName.trim() || undefined,
      action: appliedFilters.action || undefined,
      recordID: recordID !== undefined && Number.isInteger(recordID) && recordID >= 0 ? recordID : undefined,
      from: startOfDayIso(appliedFilters.from),
      to: endOfDayIso(appliedFilters.to),
    };
  }, [appliedFilters, page, pageSize]);

  const { data, loading, error, reload } = useAsyncData(
    () => auditLogsService.list(queryParams),
    [queryParams],
  );

  const items = data?.items ?? [];
  const totalPages = Math.max(1, data?.totalPages ?? 1);
  const totalCount = data?.totalCount ?? 0;
  const isFiltered = Boolean(
    appliedFilters.search ||
    appliedFilters.tableName ||
    appliedFilters.action ||
    appliedFilters.recordID ||
    appliedFilters.from ||
    appliedFilters.to,
  );

  const updateDraft = <K extends keyof FilterState>(key: K, value: FilterState[K]) => {
    setDraftFilters((current) => ({ ...current, [key]: value }));
  };

  const applyFilters = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setPage(1);
    setAppliedFilters({ ...draftFilters });
  };

  const resetFilters = () => {
    setDraftFilters({ ...EMPTY_FILTERS });
    setAppliedFilters({ ...EMPTY_FILTERS });
    setPage(1);
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="flex items-center gap-2 text-2xl font-bold">
            <ClipboardList className="h-6 w-6 text-primary" />
            {t('auditLogs.title')}
          </h1>
          <p className="mt-1 max-w-3xl text-sm text-muted-foreground">{t('auditLogs.subtitle')}</p>
        </div>
        <Button type="button" variant="outline" onClick={reload} disabled={loading}>
          <RefreshCw className={cn('me-2 h-4 w-4', loading && 'animate-spin')} />
          {t('common.reload')}
        </Button>
      </div>

      <div className="flex items-start gap-2 rounded-lg border border-border bg-muted/30 p-3 text-sm text-muted-foreground">
        <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0" />
        <span>{t('auditLogs.appendOnlyNotice')}</span>
      </div>

      <form onSubmit={applyFilters}>
        <FilterBar
          actions={
            <>
              <Button type="button" variant="outline" onClick={resetFilters}>
                <FilterX className="me-2 h-4 w-4" />
                {t('common.resetFilters')}
              </Button>
              <Button type="submit">
                <Search className="me-2 h-4 w-4" />
                {t('common.applyFilters')}
              </Button>
            </>
          }
        >
          <FilterField label={t('auditLogs.search')} htmlFor="audit-search">
            <Input
              id="audit-search"
              value={draftFilters.search}
              onChange={(event) => updateDraft('search', event.target.value)}
              placeholder={t('auditLogs.searchPlaceholder')}
            />
          </FilterField>
          <FilterField label={t('auditLogs.tableName')} htmlFor="audit-table">
            <Input
              id="audit-table"
              value={draftFilters.tableName}
              onChange={(event) => updateDraft('tableName', event.target.value)}
              placeholder={t('auditLogs.tableNamePlaceholder')}
            />
          </FilterField>
          <FilterField label={t('auditLogs.action')} htmlFor="audit-action">
            <select
              id="audit-action"
              className={cn(filterControlClass, 'w-full')}
              value={draftFilters.action}
              onChange={(event) => updateDraft('action', event.target.value as AuditLogAction | '')}
            >
              <option value="">{t('common.all')}</option>
              {ACTIONS.map((action) => (
                <option key={action} value={action}>
                  {t(`auditLogs.actions.${action}`, { defaultValue: action })}
                </option>
              ))}
            </select>
          </FilterField>
          <FilterField label={t('auditLogs.recordID')} htmlFor="audit-record">
            <Input
              id="audit-record"
              type="number"
              min="0"
              step="1"
              value={draftFilters.recordID}
              onChange={(event) => updateDraft('recordID', event.target.value)}
            />
          </FilterField>
          <FilterField label={t('common.fromDate')} htmlFor="audit-from">
            <Input
              id="audit-from"
              type="date"
              value={draftFilters.from}
              onChange={(event) => updateDraft('from', event.target.value)}
            />
          </FilterField>
          <FilterField label={t('common.toDate')} htmlFor="audit-to">
            <Input
              id="audit-to"
              type="date"
              value={draftFilters.to}
              onChange={(event) => updateDraft('to', event.target.value)}
            />
          </FilterField>
        </FilterBar>
      </form>

      {loading && <LoadingState />}
      {!loading && error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && items.length === 0 && (
        <EmptyState
          message={t(isFiltered ? 'common.noFilterResults' : 'auditLogs.empty')}
        />
      )}

      {!loading && !error && items.length > 0 && (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('auditLogs.changedAt')}</TableHead>
                  <TableHead>{t('auditLogs.tableName')}</TableHead>
                  <TableHead>{t('auditLogs.recordID')}</TableHead>
                  <TableHead>{t('auditLogs.action')}</TableHead>
                  <TableHead>{t('auditLogs.changedBy')}</TableHead>
                  <TableHead>{t('auditLogs.changedFields')}</TableHead>
                  <TableHead className="text-end">{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {items.map((log) => {
                  const fields = changedFields(log);
                  const fieldsLabel = fields.length > 6
                    ? `${fields.slice(0, 6).join(', ')} +${fields.length - 6}`
                    : fields.join(', ') || '—';
                  return (
                    <TableRow key={log.logID}>
                      <TableCell className="whitespace-nowrap" title={formatUtc(log.changedAt)}>
                        {formatDateTime(log.changedAt, language)}
                      </TableCell>
                      <TableCell className="font-medium">{log.tableName}</TableCell>
                      <TableCell className="tabular-nums">{log.recordID}</TableCell>
                      <TableCell><ActionBadge action={log.action} /></TableCell>
                      <TableCell className="max-w-44 truncate" title={log.changedByUserName ?? undefined}>
                        {log.changedByUserName || log.changedByUserID || t('auditLogs.system')}
                      </TableCell>
                      <TableCell className="max-w-72 truncate font-mono text-xs" title={fields.join(', ')}>
                        {fieldsLabel}
                      </TableCell>
                      <TableCell className="text-end">
                        <Button
                          type="button"
                          variant="ghost"
                          size="sm"
                          onClick={() => setSelectedLog(log)}
                          aria-label={`${t('common.view')} ${log.tableName} ${log.recordID}`}
                        >
                          <Eye className="me-1 h-4 w-4" />
                          {t('common.view')}
                        </Button>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <Pagination
        page={page}
        totalPages={totalPages}
        total={totalCount}
        pageSize={pageSize}
        onPageChange={setPage}
        onPageSizeChange={(size) => { setPage(1); setPageSize(size); }}
        pageSizeOptions={PAGE_SIZE_OPTIONS}
      />

      <AuditLogDetailDialog log={selectedLog} language={language} onClose={() => setSelectedLog(null)} />
    </div>
  );
}
