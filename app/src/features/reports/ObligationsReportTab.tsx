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
import { todayInput } from './dates';

export function ObligationsReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [asOf, setAsOf] = useState(todayInput());
  const report = useAsyncData(() => reportsService.obligations(labId, asOf), [labId, asOf]);

  const kpis = report.data?.kpis;
  const categories = report.data?.categories ?? [];
  const buckets = report.data?.buckets ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'category', label: t('reports.obligations.columns.category') },
      { key: 'direction', label: t('reports.obligations.columns.direction') },
      { key: 'reference', label: t('reports.obligations.columns.reference') },
      { key: 'partyName', label: t('reports.obligations.columns.party') },
      {
        key: 'dueDate',
        label: t('reports.columns.dueDate'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
      { key: 'daysOverdue', label: t('reports.obligations.columns.daysOverdue'), align: 'center' },
      {
        key: 'bucket',
        label: t('reports.obligations.columns.bucket'),
        format: (v) => t(`reports.obligations.buckets.${String(v)}`),
      },
      { key: 'amount', label: t('reports.columns.amount'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'status', label: t('reports.columns.status') },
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
                <Label htmlFor="obligations-asof">{t('reports.obligations.asOf')}</Label>
                <Input
                  id="obligations-asof"
                  type="date"
                  value={asOf}
                  onChange={(e) => setAsOf(e.target.value)}
                />
              </div>
            }
            exportNode={
              <ExportButtons
                title={t('reports.obligations.title')}
                subtitle={asOf}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.obligations.title')}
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
            <KpiCard label={t('reports.obligations.kpis.payables')} value={money(kpis.totalPayables)} tone="warning" />
            <KpiCard label={t('reports.obligations.kpis.receivables')} value={money(kpis.totalReceivables)} tone="success" />
            <KpiCard label={t('reports.obligations.kpis.overduePayables')} value={money(kpis.overduePayables)} tone="danger" />
            <KpiCard label={t('reports.obligations.kpis.overdueReceivables')} value={money(kpis.overdueReceivables)} tone="danger" />
            <KpiCard label={t('reports.obligations.kpis.dueNext30')} value={money(kpis.dueNext30Days)} />
          </KpiGrid>

          <div className="grid gap-3 lg:grid-cols-2">
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.obligations.bucketsTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.obligations.columns.bucket')}</TableHead>
                      <TableHead className="text-end">{t('reports.obligations.directions.Payable')}</TableHead>
                      <TableHead className="text-end">{t('reports.obligations.directions.Receivable')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {buckets.map((bucket) => (
                      <TableRow key={bucket.key}>
                        <TableCell>{t(`reports.obligations.buckets.${bucket.key}`)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(bucket.payables)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(bucket.receivables)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.obligations.categoriesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.obligations.columns.category')}</TableHead>
                      <TableHead>{t('reports.obligations.columns.direction')}</TableHead>
                      <TableHead className="text-center">{t('reports.profitability.columns.cases')}</TableHead>
                      <TableHead className="text-end">{t('reports.columns.amount')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {categories.map((category) => (
                      <TableRow key={`${category.category}-${category.direction}`}>
                        <TableCell>{category.category}</TableCell>
                        <TableCell>{t(`reports.obligations.directions.${category.direction}`)}</TableCell>
                        <TableCell className="text-center">{category.count}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(category.amount)}</TableCell>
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
                      <TableRow key={`${row.reference}-${index}`}>
                        <TableCell className="font-medium">{row.category}</TableCell>
                        <TableCell>{t(`reports.obligations.directions.${row.direction}`)}</TableCell>
                        <TableCell>{row.reference}</TableCell>
                        <TableCell>{row.partyName || '—'}</TableCell>
                        <TableCell className="text-center">{row.dueDate ? date(row.dueDate) : '—'}</TableCell>
                        <TableCell className="text-center">{row.daysOverdue || '—'}</TableCell>
                        <TableCell>{t(`reports.obligations.buckets.${row.bucket}`)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.amount)}</TableCell>
                        <TableCell>{row.status}</TableCell>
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
