import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { useAuth } from '@/auth/AuthContext';
import { hasPermission, isAdmin } from '@/auth/access';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { reportsService } from '@/api/services';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { ReportFilters } from './ReportFilters';
import { KpiCard, KpiGrid } from './KpiCard';
import { daysAgoInput, todayInput } from './dates';

const GROUP_OPTIONS = ['reason', 'clinic', 'technician', 'product'];

export function ReworkReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const canSeeFinancials = isAdmin(user) || hasPermission(user, 'reports.financial');

  const [from, setFrom] = useState(daysAgoInput(90));
  const [to, setTo] = useState(todayInput());
  const [groupBy, setGroupBy] = useState('reason');

  const report = useAsyncData(
    () => reportsService.rework(labId, { from, to, groupBy }),
    [labId, from, to, groupBy],
  );

  const kpis = report.data?.kpis;
  const groups = report.data?.groups ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(() => {
    const base: PrintColumn[] = [
      { key: 'caseNumber', label: t('reports.columns.caseNumber') },
      { key: 'clinicName', label: t('reports.columns.clinic') },
      { key: 'technicianName', label: t('reports.columns.technician') },
      { key: 'reason', label: t('reports.rework.columns.reason'), format: (v) => t(`reports.rework.reasons.${v}`, String(v)) },
      { key: 'faultSide', label: t('reports.rework.columns.faultSide'), format: (v) => t(`reports.rework.faultSides.${v}`, String(v)) },
      { key: 'requestDate', label: t('reports.columns.requestDate'), align: 'center', format: (v) => (v ? date(String(v)) : '—') },
      { key: 'status', label: t('reports.columns.status'), format: (v) => t(`reports.rework.statuses.${v}`, String(v)) },
    ];
    if (canSeeFinancials) {
      base.push({ key: 'reworkCost', label: t('reports.rework.columns.cost'), align: 'end', format: (v) => money(Number(v)) });
    }
    return base;
  }, [t, money, date, canSeeFinancials]);

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="p-4">
          <ReportFilters
            from={from}
            to={to}
            onFromChange={setFrom}
            onToChange={setTo}
            groupBy={groupBy}
            onGroupByChange={setGroupBy}
            groupByOptions={GROUP_OPTIONS}
            exportNode={
              <ExportButtons
                title={t('reports.rework.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.rework.title')}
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
            <KpiCard label={t('reports.rework.kpis.total')} value={kpis.totalReworks} />
            <KpiCard
              label={t('reports.rework.kpis.rate')}
              value={`${kpis.reworkRate}%`}
              tone={kpis.reworkRate > 5 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.rework.kpis.pending')} value={kpis.pendingReworks} tone="warning" />
            {canSeeFinancials && (
              <>
                <KpiCard label={t('reports.rework.kpis.totalCost')} value={money(kpis.totalCost)} tone="danger" />
                <KpiCard label={t('reports.rework.kpis.warrantyCost')} value={money(kpis.warrantyCoveredCost)} />
              </>
            )}
          </KpiGrid>

          <Card>
            <CardContent className="overflow-x-auto p-0">
              <p className="p-4 pb-2 text-sm font-medium">{t('reports.rework.groupsTitle')}</p>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('reports.rework.columns.group')}</TableHead>
                    <TableHead className="text-end">{t('reports.rework.columns.count')}</TableHead>
                    <TableHead className="text-end">{t('reports.rework.columns.share')}</TableHead>
                    {canSeeFinancials && (
                      <TableHead className="text-end">{t('reports.rework.columns.cost')}</TableHead>
                    )}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {groups.map((group) => (
                    <TableRow key={group.groupKey}>
                      <TableCell>{group.groupKey}</TableCell>
                      <TableCell className="text-end tabular-nums">{group.count}</TableCell>
                      <TableCell className="text-end tabular-nums">{group.share}%</TableCell>
                      {canSeeFinancials && (
                        <TableCell className="text-end tabular-nums">{money(group.cost)}</TableCell>
                      )}
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>

          <div>
            <p className="mb-2 text-sm font-medium">{t('reports.rework.rowsTitle')}</p>
            {rows.length === 0 ? (
              <EmptyState />
            ) : (
              <Card>
                <CardContent className="overflow-x-auto p-0">
                  <Table>
                    <TableHeader>
                      <TableRow>
                        {columns.map((column) => (
                          <TableHead key={column.key}>{column.label}</TableHead>
                        ))}
                        <TableHead>{t('reports.rework.columns.warranty')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {rows.map((row) => (
                        <TableRow key={row.reworkID}>
                          <TableCell className="font-medium">{row.caseNumber}</TableCell>
                          <TableCell>{row.clinicName}</TableCell>
                          <TableCell>{row.technicianName || '—'}</TableCell>
                          <TableCell>{t(`reports.rework.reasons.${row.reason}`, row.reason)}</TableCell>
                          <TableCell>
                            {row.faultSide ? t(`reports.rework.faultSides.${row.faultSide}`, row.faultSide) : '—'}
                          </TableCell>
                          <TableCell className="text-center">{date(row.requestDate)}</TableCell>
                          <TableCell>{t(`reports.rework.statuses.${row.status}`, row.status)}</TableCell>
                          {canSeeFinancials && (
                            <TableCell className="text-end tabular-nums">{money(row.reworkCost)}</TableCell>
                          )}
                          <TableCell>
                            {row.isCoveredByWarranty ? (
                              <Badge variant="secondary">{t('reports.rework.warrantyCovered')}</Badge>
                            ) : (
                              '—'
                            )}
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </CardContent>
              </Card>
            )}
          </div>
        </>
      )}
    </div>
  );
}
