import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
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

const SELECT_CLASS = 'h-9 rounded-md border border-input bg-transparent px-3 text-sm';

export function SalaryAccrualReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, monthName } = useFormat();

  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  const report = useAsyncData(
    () => reportsService.salaryAccrual(labId, { year, month }),
    [labId, year, month],
  );

  const kpis = report.data?.kpis;
  const technicians = report.data?.technicians ?? [];
  const trend = report.data?.trend ?? [];

  const years = useMemo(() => {
    const current = new Date().getFullYear();
    return Array.from({ length: 5 }, (_, index) => current - index);
  }, []);

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'name', label: t('reports.salaryAccrual.columns.technician') },
      { key: 'logCount', label: t('reports.salaryAccrual.columns.logs'), align: 'center' },
      { key: 'pendingLogCount', label: t('reports.salaryAccrual.columns.pendingLogs'), align: 'center' },
      { key: 'pendingAmount', label: t('reports.salaryAccrual.columns.pending'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'accruedAmount', label: t('reports.salaryAccrual.columns.accrued'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'totalAmount', label: t('reports.salaryAccrual.columns.total'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'paidAmount', label: t('reports.salaryAccrual.columns.paid'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'variance', label: t('reports.salaryAccrual.columns.variance'), align: 'end', format: (v) => money(Number(v)) },
    ],
    [t, money],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="p-4">
          <ReportFilters
            extra={
              <>
                <div className="space-y-1">
                  <Label htmlFor="salary-year">{t('reports.salaryAccrual.year')}</Label>
                  <select
                    id="salary-year"
                    value={year}
                    onChange={(e) => setYear(Number(e.target.value))}
                    className={SELECT_CLASS}
                  >
                    {years.map((option) => (
                      <option key={option} value={option}>
                        {option}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="salary-month">{t('reports.salaryAccrual.month')}</Label>
                  <select
                    id="salary-month"
                    value={month}
                    onChange={(e) => setMonth(Number(e.target.value))}
                    className={SELECT_CLASS}
                  >
                    {Array.from({ length: 12 }, (_, index) => index + 1).map((option) => (
                      <option key={option} value={option}>
                        {monthName(option)}
                      </option>
                    ))}
                  </select>
                </div>
              </>
            }
            exportNode={
              <ExportButtons
                title={t('reports.salaryAccrual.title')}
                subtitle={`${monthName(month)} ${year}`}
                columns={columns}
                rows={technicians as unknown as Record<string, unknown>[]}
                fileName={t('reports.salaryAccrual.title')}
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
            <KpiCard label={t('reports.salaryAccrual.kpis.logs')} value={kpis.logCount} />
            <KpiCard label={t('reports.salaryAccrual.kpis.pendingLogs')} value={kpis.pendingLogCount} tone="warning" />
            <KpiCard label={t('reports.salaryAccrual.kpis.accruedLogs')} value={kpis.accruedLogCount} tone="success" />
            <KpiCard label={t('reports.salaryAccrual.kpis.pendingAmount')} value={money(kpis.pendingAmount)} tone="warning" />
            <KpiCard label={t('reports.salaryAccrual.kpis.accruedAmount')} value={money(kpis.accruedAmount)} tone="success" />
            <KpiCard label={t('reports.salaryAccrual.kpis.total')} value={money(kpis.totalAmount)} />
            <KpiCard label={t('reports.salaryAccrual.kpis.paid')} value={money(kpis.paidAmount)} />
            <KpiCard
              label={t('reports.salaryAccrual.kpis.outstanding')}
              value={money(kpis.outstanding)}
              tone={kpis.outstanding > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.salaryAccrual.kpis.technicians')} value={kpis.technicianCount} />
          </KpiGrid>

          {technicians.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.salaryAccrual.techniciansTitle')}</CardTitle></CardHeader>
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
                    {technicians.map((row) => (
                      <TableRow key={row.technicianID}>
                        <TableCell className="font-medium">{row.name}</TableCell>
                        <TableCell className="text-center">{row.logCount}</TableCell>
                        <TableCell className="text-center">{row.pendingLogCount}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.pendingAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.accruedAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums font-medium">{money(row.totalAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.paidAmount)}</TableCell>
                        <TableCell className={`text-end tabular-nums ${row.variance > 0 ? 'text-destructive' : ''}`}>
                          {money(row.variance)}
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
              <CardHeader><CardTitle className="text-base">{t('reports.salaryAccrual.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.salaryAccrual.trendColumns.period')}</TableHead>
                      <TableHead className="text-end">{t('reports.salaryAccrual.trendColumns.accrued')}</TableHead>
                      <TableHead className="text-end">{t('reports.salaryAccrual.trendColumns.paid')}</TableHead>
                      <TableHead className="text-center">{t('reports.salaryAccrual.trendColumns.logs')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.accruedAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.paidAmount)}</TableCell>
                        <TableCell className="text-center">{point.logCount}</TableCell>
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
