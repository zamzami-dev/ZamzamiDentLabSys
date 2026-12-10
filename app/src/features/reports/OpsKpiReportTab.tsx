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
import { reportsService } from '@/api/services';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { ReportFilters } from './ReportFilters';
import { KpiCard, KpiGrid } from './KpiCard';
import { daysAgoInput, todayInput } from './dates';

export function OpsKpiReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());
  const [groupBy, setGroupBy] = useState('month');

  const report = useAsyncData(
    () => reportsService.opsKpi(labId, { from, to, groupBy }),
    [labId, from, to, groupBy],
  );

  const data = report.data;
  const trend = data?.trend ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'period', label: t('reports.columns.period') },
      { key: 'received', label: t('reports.opsKpi.columns.received'), align: 'center' },
      { key: 'delivered', label: t('reports.opsKpi.columns.delivered'), align: 'center' },
      { key: 'onTimeRate', label: t('reports.opsKpi.columns.onTimeRate'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
      {
        key: 'avgTurnaroundDays',
        label: t('reports.opsKpi.columns.avgTurnaround'),
        align: 'center',
        format: (v) => `${Number(v).toFixed(1)}`,
      },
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
                title={t('reports.opsKpi.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={trend as unknown as Record<string, unknown>[]}
                fileName={t('reports.opsKpi.title')}
              />
            }
          />
        </CardContent>
      </Card>

      {report.error && <ErrorState message={report.error} onRetry={report.reload} />}
      {report.loading && <LoadingState />}

      {!report.loading && !report.error && data && (
        <>
          <KpiGrid>
            <KpiCard label={t('reports.opsKpi.kpis.received')} value={data.received} />
            <KpiCard label={t('reports.opsKpi.kpis.delivered')} value={data.delivered} />
            <KpiCard label={t('reports.opsKpi.kpis.wip')} value={data.wip} tone="warning" />
            <KpiCard label={t('reports.opsKpi.kpis.cancelled')} value={data.cancelled} tone={data.cancelled > 0 ? 'danger' : 'default'} />
            <KpiCard
              label={t('reports.opsKpi.kpis.onTimeRate')}
              value={`${data.onTimeRate}%`}
              tone={data.onTimeRate >= 90 ? 'success' : 'warning'}
            />
            <KpiCard label={t('reports.opsKpi.kpis.onTimeDelivered')} value={data.onTimeDelivered} tone="success" />
            <KpiCard
              label={t('reports.opsKpi.kpis.lateDelivered')}
              value={data.lateDelivered}
              tone={data.lateDelivered > 0 ? 'danger' : 'default'}
            />
            <KpiCard
              label={t('reports.opsKpi.kpis.avgTurnaround')}
              value={`${data.avgTurnaroundDays}`}
              hint={t('reports.units.days')}
            />
            <KpiCard
              label={t('reports.opsKpi.kpis.reworkRate')}
              value={`${data.reworkRate}%`}
              tone={data.reworkRate > 5 ? 'danger' : 'success'}
            />
            <KpiCard
              label={t('reports.opsKpi.kpis.qcPassRate')}
              value={`${data.qcPassRate}%`}
              tone={data.qcPassRate >= 90 ? 'success' : 'warning'}
            />
            <KpiCard
              label={t('reports.opsKpi.kpis.cancellationRate')}
              value={`${data.cancellationRate}%`}
              tone={data.cancellationRate > 5 ? 'danger' : 'default'}
            />
          </KpiGrid>

          <Card>
            <CardContent className="overflow-x-auto p-0">
              <p className="p-4 pb-2 text-sm font-medium">{t('reports.opsKpi.trendTitle')}</p>
              <Table>
                <TableHeader>
                  <TableRow>
                    {columns.map((column) => (
                      <TableHead key={column.key}>{column.label}</TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {trend.map((row) => (
                    <TableRow key={row.period}>
                      <TableCell className="font-medium">{row.period}</TableCell>
                      <TableCell className="text-center tabular-nums">{row.received}</TableCell>
                      <TableCell className="text-center tabular-nums">{row.delivered}</TableCell>
                      <TableCell className="text-center tabular-nums">{row.onTimeRate.toFixed(1)}%</TableCell>
                      <TableCell className="text-center tabular-nums">{row.avgTurnaroundDays.toFixed(1)}</TableCell>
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
