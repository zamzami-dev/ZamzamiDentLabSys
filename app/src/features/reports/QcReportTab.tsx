import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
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

export function QcReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());
  const [groupBy, setGroupBy] = useState('month');

  const report = useAsyncData(
    () => reportsService.qc(labId, { from, to, groupBy }),
    [labId, from, to, groupBy],
  );

  const kpis = report.data?.kpis;
  const rows = report.data?.rows ?? [];
  const trend = report.data?.trend ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'technicianName', label: t('reports.columns.technician') },
      { key: 'inspected', label: t('reports.qc.columns.inspected'), align: 'center' },
      { key: 'passed', label: t('reports.qc.columns.passed'), align: 'center' },
      { key: 'failed', label: t('reports.qc.columns.failed'), align: 'center' },
      { key: 'passRate', label: t('reports.qc.columns.passRate'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
      {
        key: 'avgDurationHours',
        label: t('reports.qc.columns.avgDuration'),
        align: 'center',
        format: (v) => `${Number(v).toFixed(1)}`,
      },
      {
        key: 'lastFailureAt',
        label: t('reports.qc.columns.lastFailure'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
    ],
    [t, date],
  );

  const trendColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'period', label: t('reports.columns.period') },
      { key: 'inspected', label: t('reports.qc.columns.inspected'), align: 'center' },
      { key: 'passed', label: t('reports.qc.columns.passed'), align: 'center' },
      { key: 'failed', label: t('reports.qc.columns.failed'), align: 'center' },
      { key: 'passRate', label: t('reports.qc.columns.passRate'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
    ],
    [t],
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
            groupBy={groupBy}
            onGroupByChange={setGroupBy}
            exportNode={
              <ExportButtons
                title={t('reports.qc.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.qc.title')}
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
            <KpiCard label={t('reports.qc.kpis.inspected')} value={kpis.inspected} />
            <KpiCard label={t('reports.qc.kpis.passed')} value={kpis.passed} tone="success" />
            <KpiCard label={t('reports.qc.kpis.failed')} value={kpis.failed} tone={kpis.failed > 0 ? 'danger' : 'default'} />
            <KpiCard
              label={t('reports.qc.kpis.passRate')}
              value={`${kpis.passRate}%`}
              tone={kpis.passRate >= 90 ? 'success' : 'warning'}
            />
            <KpiCard
              label={t('reports.qc.kpis.avgDuration')}
              value={`${kpis.avgDurationHours}`}
              hint={t('reports.units.hours')}
            />
          </KpiGrid>

          <div>
            <p className="mb-2 text-sm font-medium">{t('reports.qc.rowsTitle')}</p>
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
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {rows.map((row, index) => (
                        <TableRow key={`${row.technicianID ?? 'none'}-${index}`}>
                          <TableCell className="font-medium">{row.technicianName}</TableCell>
                          <TableCell className="text-center tabular-nums">{row.inspected}</TableCell>
                          <TableCell className="text-center tabular-nums text-emerald-600">{row.passed}</TableCell>
                          <TableCell className="text-center tabular-nums text-destructive">{row.failed}</TableCell>
                          <TableCell className="text-center tabular-nums">{row.passRate.toFixed(1)}%</TableCell>
                          <TableCell className="text-center tabular-nums">{row.avgDurationHours.toFixed(1)}</TableCell>
                          <TableCell className="text-center">{row.lastFailureAt ? date(row.lastFailureAt) : '—'}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </CardContent>
              </Card>
            )}
          </div>

          <Card>
            <CardContent className="overflow-x-auto p-0">
              <div className="flex items-center justify-between p-4 pb-2">
                <p className="text-sm font-medium">{t('reports.qc.trendTitle')}</p>
                <ExportButtons
                  title={t('reports.qc.trendTitle')}
                  subtitle={`${from} → ${to}`}
                  columns={trendColumns}
                  rows={trend as unknown as Record<string, unknown>[]}
                  fileName={`${t('reports.qc.title')} - ${t('reports.qc.trendTitle')}`}
                />
              </div>
              <Table>
                <TableHeader>
                  <TableRow>
                    {trendColumns.map((column) => (
                      <TableHead key={column.key}>{column.label}</TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {trend.map((row) => (
                    <TableRow key={row.period}>
                      <TableCell className="font-medium">{row.period}</TableCell>
                      <TableCell className="text-center tabular-nums">{row.inspected}</TableCell>
                      <TableCell className="text-center tabular-nums text-emerald-600">{row.passed}</TableCell>
                      <TableCell className="text-center tabular-nums text-destructive">{row.failed}</TableCell>
                      <TableCell className="text-center tabular-nums">{row.passRate.toFixed(1)}%</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </>
      )}
    </div>
  );
}
