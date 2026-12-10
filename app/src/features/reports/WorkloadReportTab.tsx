import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Progress } from '@/components/ui/progress';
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
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { ReportFilters } from './ReportFilters';
import { KpiCard, KpiGrid } from './KpiCard';
import { todayInput } from './dates';

export function WorkloadReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();

  const [asOf, setAsOf] = useState(todayInput());
  const report = useAsyncData(() => reportsService.workload(labId, asOf), [labId, asOf]);

  const rows = report.data?.rows ?? [];
  const totalOpenSteps = report.data?.totalOpenSteps ?? 0;
  const totalOverdueSteps = report.data?.totalOverdueSteps ?? 0;

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'technicianName', label: t('reports.columns.technician') },
      { key: 'specialization', label: t('reports.columns.specialization') },
      { key: 'dailyCapacity', label: t('reports.workload.columns.capacity'), align: 'center' },
      { key: 'openSteps', label: t('reports.workload.columns.openSteps'), align: 'center' },
      { key: 'overdueSteps', label: t('reports.workload.columns.overdueSteps'), align: 'center' },
      { key: 'dueToday', label: t('reports.workload.columns.dueToday'), align: 'center' },
      { key: 'avgOpenDays', label: t('reports.workload.columns.avgOpenDays'), align: 'center' },
      { key: 'oldestOpenDays', label: t('reports.workload.columns.oldestOpenDays'), align: 'center' },
      { key: 'utilization', label: t('reports.workload.columns.utilization'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
    ],
    [t],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="p-4">
          <ReportFilters
            extra={
              <div className="space-y-1">
                <Label htmlFor="workload-asof">{t('reports.workload.asOf')}</Label>
                <Input id="workload-asof" type="date" value={asOf} onChange={(e) => setAsOf(e.target.value)} />
              </div>
            }
            exportNode={
              <ExportButtons
                title={t('reports.workload.title')}
                subtitle={asOf}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.workload.title')}
              />
            }
          />
        </CardContent>
      </Card>

      {report.error && <ErrorState message={report.error} onRetry={report.reload} />}
      {report.loading && <LoadingState />}

      {!report.loading && !report.error && (
        <>
          <KpiGrid>
            <KpiCard label={t('reports.workload.kpis.technicians')} value={rows.length} />
            <KpiCard label={t('reports.workload.kpis.openSteps')} value={totalOpenSteps} />
            <KpiCard
              label={t('reports.workload.kpis.overdueSteps')}
              value={totalOverdueSteps}
              tone={totalOverdueSteps > 0 ? 'danger' : 'success'}
            />
            <KpiCard
              label={t('reports.workload.kpis.overloaded')}
              value={rows.filter((row) => row.utilization > 100).length}
              tone="warning"
            />
          </KpiGrid>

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
                    {rows.map((row) => (
                      <TableRow key={row.technicianID}>
                        <TableCell className="font-medium">{row.technicianName}</TableCell>
                        <TableCell>{row.specialization || '—'}</TableCell>
                        <TableCell className="text-center tabular-nums">{row.dailyCapacity}</TableCell>
                        <TableCell className="text-center tabular-nums">{row.openSteps}</TableCell>
                        <TableCell
                          className={
                            row.overdueSteps > 0
                              ? 'text-center font-medium tabular-nums text-destructive'
                              : 'text-center tabular-nums'
                          }
                        >
                          {row.overdueSteps}
                        </TableCell>
                        <TableCell className="text-center tabular-nums">{row.dueToday}</TableCell>
                        <TableCell className="text-center tabular-nums">{row.avgOpenDays.toFixed(1)}</TableCell>
                        <TableCell className="text-center tabular-nums">{row.oldestOpenDays}</TableCell>
                        <TableCell>
                          <div className="flex items-center gap-2">
                            <Progress
                              value={Math.min(100, row.utilization)}
                              className={row.utilization > 100 ? 'h-2 [&>div]:bg-destructive' : 'h-2'}
                            />
                            <span
                              className={
                                row.utilization > 100
                                  ? 'w-14 text-end text-xs font-medium tabular-nums text-destructive'
                                  : 'w-14 text-end text-xs tabular-nums'
                              }
                            >
                              {row.utilization.toFixed(1)}%
                            </span>
                          </div>
                        </TableCell>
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
