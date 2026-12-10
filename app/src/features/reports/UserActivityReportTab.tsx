import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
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

export function UserActivityReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.userActivity(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const roles = report.data?.roles ?? [];
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'fullName', label: t('reports.userActivity.columns.user') },
      { key: 'userName', label: t('reports.userActivity.columns.username') },
      { key: 'roleName', label: t('reports.userActivity.columns.role') },
      {
        key: 'isActive',
        label: t('reports.userActivity.columns.active'),
        align: 'center',
        format: (v) => (v ? t('reports.userActivity.yes') : t('reports.userActivity.no')),
      },
      {
        key: 'lastLogin',
        label: t('reports.userActivity.columns.lastLogin'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
      {
        key: 'lastActivityAt',
        label: t('reports.userActivity.columns.lastActivity'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
      { key: 'auditEvents', label: t('reports.userActivity.columns.events'), align: 'center' },
      { key: 'sessions', label: t('reports.userActivity.columns.sessions'), align: 'center' },
      {
        key: 'daysSinceLogin',
        label: t('reports.userActivity.columns.daysSince'),
        align: 'center',
        format: (v) => (v == null ? '—' : String(v)),
      },
      {
        key: 'status',
        label: t('reports.userActivity.columns.status'),
        format: (v) => t(`reports.userActivity.statuses.${String(v)}`),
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
            exportNode={
              <ExportButtons
                title={t('reports.userActivity.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.userActivity.title')}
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
            <KpiCard label={t('reports.userActivity.kpis.total')} value={kpis.totalUsers} />
            <KpiCard label={t('reports.userActivity.kpis.active')} value={kpis.activeUsers} tone="success" />
            <KpiCard label={t('reports.userActivity.kpis.inactive')} value={kpis.inactiveUsers} tone="muted" />
            <KpiCard
              label={t('reports.userActivity.kpis.never')}
              value={kpis.neverLoggedIn}
              tone={kpis.neverLoggedIn > 0 ? 'warning' : 'success'}
            />
            <KpiCard label={t('reports.userActivity.kpis.loggedIn')} value={kpis.loggedInInPeriod} />
            <KpiCard label={t('reports.userActivity.kpis.withActivity')} value={kpis.usersWithActivity} />
            <KpiCard
              label={t('reports.userActivity.kpis.dormant')}
              value={kpis.dormantUsers}
              tone={kpis.dormantUsers > 0 ? 'warning' : 'success'}
            />
            <KpiCard label={t('reports.userActivity.kpis.events')} value={kpis.auditEvents} />
          </KpiGrid>

          <div className="grid gap-3 lg:grid-cols-2">
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.userActivity.rolesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.userActivity.roleColumns.role')}</TableHead>
                      <TableHead className="text-center">{t('reports.userActivity.roleColumns.users')}</TableHead>
                      <TableHead className="text-center">{t('reports.userActivity.roleColumns.active')}</TableHead>
                      <TableHead className="text-center">{t('reports.userActivity.roleColumns.events')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {roles.map((role) => (
                      <TableRow key={role.roleID}>
                        <TableCell className="font-medium">{role.roleName}</TableCell>
                        <TableCell className="text-center">{role.users}</TableCell>
                        <TableCell className="text-center">{role.activeUsers}</TableCell>
                        <TableCell className="text-center">{role.auditEvents}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.userActivity.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.userActivity.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.userActivity.trendColumns.events')}</TableHead>
                      <TableHead className="text-center">{t('reports.userActivity.trendColumns.users')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.auditEvents}</TableCell>
                        <TableCell className="text-center">{point.activeUsers}</TableCell>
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
              <CardHeader><CardTitle className="text-base">{t('reports.userActivity.rowsTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {columns.map((column) => (
                        <TableHead key={column.key}>{column.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((row) => (
                      <TableRow key={row.userID}>
                        <TableCell className="font-medium">{row.fullName}</TableCell>
                        <TableCell>{row.userName}</TableCell>
                        <TableCell>{row.roleName}</TableCell>
                        <TableCell className="text-center">
                          {row.isActive ? t('reports.userActivity.yes') : t('reports.userActivity.no')}
                        </TableCell>
                        <TableCell className="text-center">{row.lastLogin ? date(row.lastLogin) : '—'}</TableCell>
                        <TableCell className="text-center">
                          {row.lastActivityAt ? date(row.lastActivityAt) : '—'}
                        </TableCell>
                        <TableCell className="text-center">{row.auditEvents}</TableCell>
                        <TableCell className="text-center">{row.sessions}</TableCell>
                        <TableCell className="text-center">{row.daysSinceLogin ?? '—'}</TableCell>
                        <TableCell>{t(`reports.userActivity.statuses.${row.status}`)}</TableCell>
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
