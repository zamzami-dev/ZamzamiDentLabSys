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

export function CollectionsReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.collections(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const methods = report.data?.methods ?? [];
  const clinics = report.data?.clinics ?? [];
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'paymentDate', label: t('reports.collections.columns.date'), align: 'center', format: (v) => date(String(v)) },
      { key: 'clinicName', label: t('reports.collections.columns.clinic') },
      { key: 'invoiceNumber', label: t('reports.collections.columns.invoice') },
      { key: 'amount', label: t('reports.collections.columns.amount'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'method', label: t('reports.collections.columns.method') },
      { key: 'reference', label: t('reports.collections.columns.reference') },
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
                title={t('reports.collections.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.collections.title')}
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
            <KpiCard label={t('reports.collections.kpis.collected')} value={money(kpis.totalCollected)} tone="success" />
            <KpiCard label={t('reports.collections.kpis.payments')} value={kpis.paymentCount} />
            <KpiCard label={t('reports.collections.kpis.avg')} value={money(kpis.avgPayment)} />
            <KpiCard label={t('reports.collections.kpis.clinics')} value={kpis.clinicsPaid} />
            <KpiCard label={t('reports.collections.kpis.methods')} value={kpis.methodsUsed} />
          </KpiGrid>

          {rows.length === 0 ? (
            <EmptyState />
          ) : (
            <div className="grid gap-3 lg:grid-cols-2">
              <Card>
                <CardHeader><CardTitle className="text-base">{t('reports.collections.methodsTitle')}</CardTitle></CardHeader>
                <CardContent className="overflow-x-auto p-0">
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('reports.collections.methodColumns.method')}</TableHead>
                        <TableHead className="text-center">{t('reports.collections.methodColumns.count')}</TableHead>
                        <TableHead className="text-end">{t('reports.collections.methodColumns.amount')}</TableHead>
                        <TableHead className="text-center">{t('reports.collections.methodColumns.share')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {methods.map((method) => (
                        <TableRow key={method.method}>
                          <TableCell>{method.method}</TableCell>
                          <TableCell className="text-center">{method.count}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(method.amount)}</TableCell>
                          <TableCell className="text-center">{method.share}%</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </CardContent>
              </Card>

              <Card>
                <CardHeader><CardTitle className="text-base">{t('reports.collections.clinicsTitle')}</CardTitle></CardHeader>
                <CardContent className="overflow-x-auto p-0">
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('reports.collections.clinicColumns.clinic')}</TableHead>
                        <TableHead className="text-center">{t('reports.collections.clinicColumns.count')}</TableHead>
                        <TableHead className="text-end">{t('reports.collections.clinicColumns.amount')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {clinics.map((clinic) => (
                        <TableRow key={clinic.clinicID}>
                          <TableCell>{clinic.clinicName}</TableCell>
                          <TableCell className="text-center">{clinic.count}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(clinic.amount)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </CardContent>
              </Card>
            </div>
          )}

          {rows.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.collections.rowsTitle')}</CardTitle></CardHeader>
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
                      <TableRow key={row.paymentID}>
                        <TableCell className="text-center">{date(row.paymentDate)}</TableCell>
                        <TableCell className="font-medium">{row.clinicName || '—'}</TableCell>
                        <TableCell>{row.invoiceNumber || '—'}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.amount)}</TableCell>
                        <TableCell>{row.method}</TableCell>
                        <TableCell>{row.reference || '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.collections.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.collections.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.collections.trendColumns.count')}</TableHead>
                      <TableHead className="text-end">{t('reports.collections.trendColumns.amount')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.count}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.amount)}</TableCell>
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
