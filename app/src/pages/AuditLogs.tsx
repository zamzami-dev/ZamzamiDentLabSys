import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { Search, History, ChevronLeft, ChevronRight } from 'lucide-react';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { auditLogsService } from '@/api/services';
import type { AuditLogDto } from '@/api/types';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';

const PAGE_SIZE = 25;

const actionVariant: Record<string, 'default' | 'secondary' | 'destructive' | 'outline'> = {
  INSERT: 'default',
  UPDATE: 'secondary',
  DELETE: 'destructive',
};

function truncate(value: string | null | undefined, max = 120): string {
  if (!value) return '—';
  return value.length > max ? `${value.slice(0, max)}…` : value;
}

export default function AuditLogs() {
  const { t } = useTranslation();
  const { dateTime } = useFormat();

  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);

  const { data, loading, error, reload } = useAsyncData(
    () => auditLogsService.list({ page, pageSize: PAGE_SIZE, search: search.trim() || undefined }),
    [page, search],
  );

  const logs = useMemo(() => data?.items ?? [], [data]);
  const totalPages = data?.totalPages ?? 0;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">{t('auditLogs.title')}</h1>
        <p className="text-sm text-muted-foreground">{t('auditLogs.subtitle')}</p>
      </div>

      <Card>
        <CardContent className="p-4">
          <div className="relative max-w-sm">
            <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
            <Input
              placeholder={t('auditLogs.search')}
              value={search}
              onChange={(e) => {
                setPage(1);
                setSearch(e.target.value);
              }}
              className="ps-10"
            />
          </div>
        </CardContent>
      </Card>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && logs.length === 0 && <EmptyState message={t('auditLogs.empty')} />}

      {!loading && !error && logs.length > 0 && (
        <Card>
          <CardContent className="overflow-x-auto p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="whitespace-nowrap">{t('auditLogs.changedAt')}</TableHead>
                  <TableHead className="whitespace-nowrap">{t('auditLogs.user')}</TableHead>
                  <TableHead className="whitespace-nowrap">{t('auditLogs.table')}</TableHead>
                  <TableHead className="whitespace-nowrap">{t('auditLogs.record')}</TableHead>
                  <TableHead className="whitespace-nowrap">{t('auditLogs.action')}</TableHead>
                  <TableHead className="w-[340px]">{t('auditLogs.details')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {logs.map((log: AuditLogDto) => {
                  const details = log.newValues ?? log.oldValues;
                  return (
                    <TableRow key={log.logID}>
                      <TableCell className="whitespace-nowrap tabular-nums text-muted-foreground">
                        {dateTime(log.changedAt)}
                      </TableCell>
                      <TableCell className="whitespace-nowrap">
                        {log.changedByUserName || '—'}
                      </TableCell>
                      <TableCell className="whitespace-nowrap">
                        <span className="font-medium">{log.tableName}</span>
                      </TableCell>
                      <TableCell className="whitespace-nowrap tabular-nums">
                        #{log.recordID}
                      </TableCell>
                      <TableCell>
                        <Badge variant={actionVariant[log.action] ?? 'outline'}>
                          {t(`auditLogs.actions.${log.action.toLowerCase()}`, log.action)}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground">
                        <span
                          dir="ltr"
                          className="block max-w-[340px] truncate text-start font-mono"
                          title={details ?? undefined}
                        >
                          {truncate(details)}
                        </span>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>

            <div className="flex items-center justify-between border-t border-border px-4 py-3 text-sm">
              <span className="text-muted-foreground">
                {t('auditLogs.pageOf', { page: data?.page ?? 1, total: totalPages || 1 })}
              </span>
              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={!data?.hasPreviousPage}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  <ChevronLeft className="me-1 h-4 w-4" />
                  {t('common.previous')}
                </Button>
                <Button
                  variant="outline"
                  size="sm"
                  disabled={!data?.hasNextPage}
                  onClick={() => setPage((p) => p + 1)}
                >
                  {t('common.next')}
                  <ChevronRight className="ms-1 h-4 w-4" />
                </Button>
              </div>
            </div>
          </CardContent>
        </Card>
      )}

      <div className="flex items-center gap-2 text-xs text-muted-foreground">
        <History className="h-4 w-4" />
        {t('auditLogs.readOnlyNote')}
      </div>
    </div>
  );
}
