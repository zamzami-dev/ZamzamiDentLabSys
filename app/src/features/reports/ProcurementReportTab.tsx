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

export function ProcurementReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(90));
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.procurement(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const suppliers = report.data?.suppliers ?? [];
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const supplierColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'supplierName', label: t('reports.procurement.supplierColumns.supplier') },
      { key: 'purchaseCount', label: t('reports.procurement.supplierColumns.purchases'), align: 'center' },
      { key: 'totalAmount', label: t('reports.procurement.supplierColumns.total'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'paidAmount', label: t('reports.procurement.supplierColumns.paid'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'outstanding', label: t('reports.procurement.supplierColumns.outstanding'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'openCount', label: t('reports.procurement.supplierColumns.open'), align: 'center' },
      { key: 'overdueCount', label: t('reports.procurement.supplierColumns.overdue'), align: 'center' },
      { key: 'avgLeadTimeDays', label: t('reports.procurement.supplierColumns.leadTime'), align: 'center' },
    ],
    [t, money],
  );

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'purchaseNumber', label: t('reports.procurement.columns.number') },
      { key: 'supplierName', label: t('reports.procurement.columns.supplier') },
      { key: 'purchaseDate', label: t('reports.procurement.columns.purchaseDate'), align: 'center', format: (v) => date(String(v)) },
      { key: 'dueDate', label: t('reports.procurement.columns.dueDate'), align: 'center', format: (v) => (v ? date(String(v)) : '—') },
      { key: 'totalAmount', label: t('reports.procurement.columns.total'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'amountPaid', label: t('reports.procurement.columns.paid'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'balance', label: t('reports.procurement.columns.balance'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'status', label: t('reports.columns.status') },
      { key: 'paymentStatus', label: t('reports.procurement.columns.paymentStatus') },
      { key: 'leadTimeDays', label: t('reports.procurement.columns.leadTime'), align: 'center' },
      { key: 'isOverdue', label: t('reports.procurement.columns.overdue'), align: 'center', format: (v) => (v ? '✓' : '—') },
    ],
    [t, money, date],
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
                title={t('reports.procurement.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.procurement.title')}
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
            <KpiCard label={t('reports.procurement.kpis.purchases')} value={kpis.purchaseCount} />
            <KpiCard label={t('reports.procurement.kpis.total')} value={money(kpis.totalAmount)} />
            <KpiCard label={t('reports.procurement.kpis.paid')} value={money(kpis.paidAmount)} tone="success" />
            <KpiCard label={t('reports.procurement.kpis.outstanding')} value={money(kpis.outstanding)} tone="warning" />
            <KpiCard label={t('reports.procurement.kpis.open')} value={kpis.openCount} />
            <KpiCard
              label={t('reports.procurement.kpis.overdue')}
              value={kpis.overdueCount}
              tone={kpis.overdueCount > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.procurement.kpis.leadTime')} value={`${kpis.avgLeadTimeDays} ${t('reports.units.days')}`} />
          </KpiGrid>

          {suppliers.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.procurement.suppliersTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {supplierColumns.map((column) => (
                        <TableHead key={column.key}>{column.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {suppliers.map((row) => (
                      <TableRow key={row.supplierID}>
                        <TableCell className="font-medium">{row.supplierName}</TableCell>
                        <TableCell className="text-center">{row.purchaseCount}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.paidAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.outstanding)}</TableCell>
                        <TableCell className="text-center">{row.openCount}</TableCell>
                        <TableCell className={`text-center ${row.overdueCount > 0 ? 'text-destructive font-medium' : ''}`}>
                          {row.overdueCount}
                        </TableCell>
                        <TableCell className="text-center">{row.avgLeadTimeDays}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {rows.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.procurement.rowsTitle')}</CardTitle></CardHeader>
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
                      <TableRow key={row.purchaseID}>
                        <TableCell className="font-medium">{row.purchaseNumber}</TableCell>
                        <TableCell>{row.supplierName}</TableCell>
                        <TableCell className="text-center">{date(row.purchaseDate)}</TableCell>
                        <TableCell className="text-center">{row.dueDate ? date(row.dueDate) : '—'}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.amountPaid)}</TableCell>
                        <TableCell className={`text-end tabular-nums ${row.balance > 0 ? 'text-destructive' : ''}`}>
                          {money(row.balance)}
                        </TableCell>
                        <TableCell>{row.status}</TableCell>
                        <TableCell>{row.paymentStatus}</TableCell>
                        <TableCell className="text-center">{row.leadTimeDays ?? '—'}</TableCell>
                        <TableCell className="text-center">{row.isOverdue ? '✓' : '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.procurement.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.procurement.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.procurement.trendColumns.count')}</TableHead>
                      <TableHead className="text-end">{t('reports.procurement.trendColumns.total')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.count}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.totalAmount)}</TableCell>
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
