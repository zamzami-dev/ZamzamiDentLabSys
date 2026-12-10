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

export function CustodyReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [asOf, setAsOf] = useState(todayInput());
  const report = useAsyncData(() => reportsService.custody(labId, asOf), [labId, asOf]);

  const kpis = report.data?.kpis;
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'custodyNumber', label: t('reports.custody.columns.number') },
      { key: 'holderName', label: t('reports.custody.columns.holder') },
      { key: 'type', label: t('reports.custody.columns.type'), format: (v) => t(`reports.custody.types.${String(v)}`) },
      { key: 'amount', label: t('reports.custody.columns.amount'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'settledAmount', label: t('reports.custody.columns.settled'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'outstanding', label: t('reports.custody.columns.outstanding'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'custodyDate', label: t('reports.custody.columns.custodyDate'), align: 'center', format: (v) => date(String(v)) },
      {
        key: 'status',
        label: t('reports.columns.status'),
        format: (v) => t(`reports.custody.statuses.${String(v)}`),
      },
      { key: 'daysOpen', label: t('reports.custody.columns.daysOpen'), align: 'center' },
      {
        key: 'lastSettlementDate',
        label: t('reports.custody.columns.lastSettlement'),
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
                <Label htmlFor="custody-asof">{t('reports.custody.asOf')}</Label>
                <Input id="custody-asof" type="date" value={asOf} onChange={(e) => setAsOf(e.target.value)} />
              </div>
            }
            exportNode={
              <ExportButtons
                title={t('reports.custody.title')}
                subtitle={asOf}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.custody.title')}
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
            <KpiCard label={t('reports.custody.kpis.total')} value={kpis.totalCustodies} />
            <KpiCard label={t('reports.custody.kpis.open')} value={kpis.openCustodies} tone="warning" />
            <KpiCard
              label={t('reports.custody.kpis.overdue')}
              value={kpis.overdueSettlements}
              tone={kpis.overdueSettlements > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.custody.kpis.amount')} value={money(kpis.totalAmount)} />
            <KpiCard label={t('reports.custody.kpis.settled')} value={money(kpis.settledAmount)} tone="success" />
            <KpiCard label={t('reports.custody.kpis.outstanding')} value={money(kpis.outstanding)} tone="danger" />
            <KpiCard label={t('reports.custody.kpis.overSettled')} value={money(kpis.overSettled)} />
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
                      <TableRow key={row.custodyID}>
                        <TableCell className="font-medium">{row.custodyNumber}</TableCell>
                        <TableCell>{row.holderName}</TableCell>
                        <TableCell>{t(`reports.custody.types.${row.type}`)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.amount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.settledAmount)}</TableCell>
                        <TableCell className={`text-end tabular-nums ${row.outstanding > 0 ? 'text-destructive font-medium' : ''}`}>
                          {money(row.outstanding)}
                        </TableCell>
                        <TableCell className="text-center">{date(row.custodyDate)}</TableCell>
                        <TableCell>{t(`reports.custody.statuses.${row.status}`)}</TableCell>
                        <TableCell className="text-center">{row.daysOpen}</TableCell>
                        <TableCell className="text-center">
                          {row.lastSettlementDate ? date(row.lastSettlementDate) : '—'}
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
