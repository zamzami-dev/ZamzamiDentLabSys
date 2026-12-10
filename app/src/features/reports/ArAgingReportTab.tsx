import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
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
import { todayInput } from './dates';

export function ArAgingReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [asOf, setAsOf] = useState(todayInput());
  const report = useAsyncData(() => reportsService.arAging(labId, asOf), [labId, asOf]);

  const kpis = report.data?.kpis;
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'clinicName', label: t('reports.columns.clinic') },
      { key: 'current', label: t('reports.arAging.columns.current'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'days1To30', label: t('reports.arAging.columns.days1To30'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'days31To60', label: t('reports.arAging.columns.days31To60'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'days61To90', label: t('reports.arAging.columns.days61To90'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'over90', label: t('reports.arAging.columns.over90'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'totalOutstanding', label: t('reports.arAging.columns.total'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'overdueAmount', label: t('reports.columns.overdue'), align: 'end', format: (v) => money(Number(v)) },
      {
        key: 'oldestDueDate',
        label: t('reports.arAging.columns.oldestDue'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
    ],
    [t, money, date],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="p-4">
          <ReportFilters
            extra={
              <div className="space-y-1">
                <Label htmlFor="ar-asof">{t('reports.arAging.asOf')}</Label>
                <Input id="ar-asof" type="date" value={asOf} onChange={(e) => setAsOf(e.target.value)} />
              </div>
            }
            exportNode={
              <ExportButtons
                title={t('reports.arAging.title')}
                subtitle={asOf}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.arAging.title')}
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
            <KpiCard label={t('reports.arAging.kpis.totalOutstanding')} value={money(kpis.totalOutstanding)} />
            <KpiCard
              label={t('reports.arAging.kpis.overdue')}
              value={money(kpis.overdueAmount)}
              tone={kpis.overdueAmount > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.arAging.kpis.over90')} value={money(kpis.over90Amount)} tone="danger" />
            <KpiCard label={t('reports.arAging.kpis.clinics')} value={kpis.clinicsWithBalance} />
            <KpiCard
              label={t('reports.arAging.kpis.overdueShare')}
              value={`${kpis.overdueShare}%`}
              tone={kpis.overdueShare > 50 ? 'danger' : 'warning'}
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
                      <TableRow key={row.clinicID}>
                        <TableCell className="font-medium">{row.clinicName}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.current)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.days1To30)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.days31To60)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.days61To90)}</TableCell>
                        <TableCell className="text-end tabular-nums text-destructive">{money(row.over90)}</TableCell>
                        <TableCell className="text-end font-medium tabular-nums">{money(row.totalOutstanding)}</TableCell>
                        <TableCell className="text-end tabular-nums text-destructive">{money(row.overdueAmount)}</TableCell>
                        <TableCell className="text-center">{row.oldestDueDate ? date(row.oldestDueDate) : '—'}</TableCell>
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
