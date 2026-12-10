import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { reportsService } from '@/api/services';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { ReportFilters } from './ReportFilters';
import { KpiCard, KpiGrid } from './KpiCard';
import { daysAgoInput, todayInput } from './dates';

export function AuditReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());
  const [table, setTable] = useState('');
  const [action, setAction] = useState('');
  const [userId, setUserId] = useState('');

  const report = useAsyncData(
    () =>
      reportsService.audit(labId, {
        from,
        to,
        table: table || undefined,
        action: action || undefined,
        userId: userId ? Number(userId) : undefined,
      }),
    [labId, from, to, table, action, userId],
  );

  const kpis = report.data?.kpis;
  const tables = report.data?.tables ?? [];
  const actions = report.data?.actions ?? [];
  const users = report.data?.users ?? [];
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'changedAt', label: t('reports.audit.columns.time'), align: 'center', format: (v) => date(String(v)) },
      { key: 'tableName', label: t('reports.audit.columns.table') },
      { key: 'recordID', label: t('reports.audit.columns.record'), align: 'center' },
      {
        key: 'action',
        label: t('reports.audit.columns.action'),
        format: (v) => t(`reports.audit.actionsList.${String(v)}`),
      },
      { key: 'changedByUserName', label: t('reports.audit.columns.user') },
      {
        key: 'changedFields',
        label: t('reports.audit.columns.fields'),
        format: (v) => (Array.isArray(v) ? v.join(', ') : ''),
      },
    ],
    [t, date],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="p-4">
          <ReportFilters
            from={from}
            to={to}
            onFromChange={setFrom}
            onToChange={setTo}
            extra={
              <>
                <div className="space-y-1">
                  <Label htmlFor="audit-table">{t('reports.audit.columns.table')}</Label>
                  <Input
                    id="audit-table"
                    list="audit-table-options"
                    value={table}
                    placeholder={t('reports.audit.allTables')}
                    onChange={(e) => setTable(e.target.value)}
                    className="w-44"
                  />
                  <datalist id="audit-table-options">
                    {tables.map((item) => (
                      <option key={item.key} value={item.key} />
                    ))}
                  </datalist>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="audit-action">{t('reports.audit.columns.action')}</Label>
                  <select
                    id="audit-action"
                    value={action}
                    onChange={(e) => setAction(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="">{t('reports.audit.allActions')}</option>
                    <option value="INSERT">{t('reports.audit.actionsList.INSERT')}</option>
                    <option value="UPDATE">{t('reports.audit.actionsList.UPDATE')}</option>
                    <option value="DELETE">{t('reports.audit.actionsList.DELETE')}</option>
                  </select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="audit-user">{t('reports.audit.columns.user')}</Label>
                  <select
                    id="audit-user"
                    value={userId}
                    onChange={(e) => setUserId(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="">{t('reports.audit.allUsers')}</option>
                    {users
                      .filter((user) => user.userID != null)
                      .map((user) => (
                        <option key={user.userID!} value={user.userID!}>
                          {user.userName}
                        </option>
                      ))}
                  </select>
                </div>
              </>
            }
            exportNode={
              <ExportButtons
                title={t('reports.audit.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.audit.title')}
              />
            }
          />
        </CardContent>
      </Card>

      {report.error && <ErrorState message={report.error} onRetry={report.reload} />}
      {report.loading && <LoadingState />}

      {!report.loading && !report.error && kpis && (
        <>
          <KpiGrid>
            <KpiCard label={t('reports.audit.kpis.total')} value={kpis.totalChanges} />
            <KpiCard label={t('reports.audit.kpis.inserts')} value={kpis.inserts} tone="success" />
            <KpiCard label={t('reports.audit.kpis.updates')} value={kpis.updates} />
            <KpiCard
              label={t('reports.audit.kpis.deletes')}
              value={kpis.deletes}
              tone={kpis.deletes > 0 ? 'danger' : 'muted'}
            />
            <KpiCard
              label={t('reports.audit.kpis.priceChanges')}
              value={kpis.priceChanges}
              tone={kpis.priceChanges > 0 ? 'warning' : 'default'}
            />
            <KpiCard label={t('reports.audit.kpis.users')} value={kpis.distinctUsers} />
            <KpiCard label={t('reports.audit.kpis.tables')} value={kpis.distinctTables} />
          </KpiGrid>

          <div className="grid gap-3 lg:grid-cols-3">
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.audit.tablesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.audit.columns.table')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.kpis.total')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {tables.map((item) => (
                      <TableRow key={item.key}>
                        <TableCell>{item.key}</TableCell>
                        <TableCell className="text-end tabular-nums">{item.count}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.audit.actionsTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.audit.columns.action')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.kpis.total')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {actions.map((item) => (
                      <TableRow key={item.key}>
                        <TableCell>{t(`reports.audit.actionsList.${item.key}`)}</TableCell>
                        <TableCell className="text-end tabular-nums">{item.count}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.audit.usersTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.audit.columns.user')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.kpis.total')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.kpis.deletes')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {users.map((item) => (
                      <TableRow key={`${item.userID ?? 'system'}-${item.userName}`}>
                        <TableCell>{item.userName}</TableCell>
                        <TableCell className="text-end tabular-nums">{item.count}</TableCell>
                        <TableCell className="text-end tabular-nums">{item.deletes}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          </div>

          {rows.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.audit.rowsTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {columns.map((column) => (
                        <TableHead key={column.key}>{column.label}</TableHead>
                      ))}
                      <TableHead>{t('reports.audit.columns.flags')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((row) => (
                      <TableRow key={row.logID}>
                        <TableCell className="whitespace-nowrap text-center">{date(row.changedAt)}</TableCell>
                        <TableCell className="font-medium">{row.tableName}</TableCell>
                        <TableCell className="text-center">{row.recordID}</TableCell>
                        <TableCell>{t(`reports.audit.actionsList.${row.action}`)}</TableCell>
                        <TableCell>{row.changedByUserName ?? '—'}</TableCell>
                        <TableCell className="max-w-72 truncate text-xs text-muted-foreground">
                          {row.changedFields.length > 0 ? row.changedFields.join(', ') : '—'}
                        </TableCell>
                        <TableCell>
                          <div className="flex flex-wrap gap-1">
                            {row.isPriceChange && (
                              <span className="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-medium text-amber-800">
                                {t('reports.audit.flags.price')}
                              </span>
                            )}
                            {row.isDeletion && (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-800">
                                {t('reports.audit.flags.delete')}
                              </span>
                            )}
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.audit.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.audit.trendColumns.period')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.trendColumns.inserts')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.trendColumns.updates')}</TableHead>
                      <TableHead className="text-end">{t('reports.audit.trendColumns.deletes')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-end tabular-nums">{point.inserts}</TableCell>
                        <TableCell className="text-end tabular-nums">{point.updates}</TableCell>
                        <TableCell className="text-end tabular-nums">{point.deletes}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </>
      )}
    </div>
  );
}
