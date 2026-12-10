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

export function InventoryUsageReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.inventoryUsage(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const rows = report.data?.rows ?? [];
  const trend = report.data?.trend ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'materialName', label: t('reports.inventoryUsage.columns.material') },
      { key: 'unit', label: t('reports.inventoryUsage.columns.unit') },
      { key: 'inQty', label: t('reports.inventoryUsage.columns.in'), align: 'end' },
      { key: 'outQty', label: t('reports.inventoryUsage.columns.out'), align: 'end' },
      { key: 'returnQty', label: t('reports.inventoryUsage.columns.returns'), align: 'end' },
      { key: 'scrapQty', label: t('reports.inventoryUsage.columns.scrap'), align: 'end' },
      { key: 'adjustQty', label: t('reports.inventoryUsage.columns.adjust'), align: 'end' },
      { key: 'consumptionCost', label: t('reports.inventoryUsage.columns.consumption'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'currentQty', label: t('reports.inventoryUsage.columns.currentQty'), align: 'end' },
      { key: 'minStockLevel', label: t('reports.inventoryUsage.columns.minStock'), align: 'end' },
      { key: 'isLow', label: t('reports.inventoryUsage.columns.low'), align: 'center', format: (v) => (v ? '✓' : '—') },
    ],
    [t, money],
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
                title={t('reports.inventoryUsage.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.inventoryUsage.title')}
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
            <KpiCard label={t('reports.inventoryUsage.kpis.consumedCost')} value={money(kpis.totalConsumedCost)} />
            <KpiCard label={t('reports.inventoryUsage.kpis.inQty')} value={kpis.totalInQty} />
            <KpiCard label={t('reports.inventoryUsage.kpis.outQty')} value={kpis.totalOutQty} />
            <KpiCard label={t('reports.inventoryUsage.kpis.materials')} value={kpis.materialsTracked} />
            <KpiCard
              label={t('reports.inventoryUsage.kpis.lowStock')}
              value={kpis.lowStockCount}
              tone={kpis.lowStockCount > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.inventoryUsage.kpis.stockValue')} value={money(kpis.stockValue)} />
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
                      <TableRow key={row.materialID}>
                        <TableCell className="font-medium">{row.materialName}</TableCell>
                        <TableCell>{row.unit}</TableCell>
                        <TableCell className="text-end tabular-nums">{row.inQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{row.outQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{row.returnQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{row.scrapQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{row.adjustQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.consumptionCost)}</TableCell>
                        <TableCell className={`text-end tabular-nums ${row.isLow ? 'text-destructive font-medium' : ''}`}>
                          {row.currentQty}
                        </TableCell>
                        <TableCell className="text-end tabular-nums">{row.minStockLevel}</TableCell>
                        <TableCell className="text-center">{row.isLow ? '✓' : '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.inventoryUsage.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.inventoryUsage.trendColumns.period')}</TableHead>
                      <TableHead className="text-end">{t('reports.inventoryUsage.trendColumns.outQty')}</TableHead>
                      <TableHead className="text-end">{t('reports.inventoryUsage.trendColumns.consumption')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-end tabular-nums">{point.outQty}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.consumptionCost)}</TableCell>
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
