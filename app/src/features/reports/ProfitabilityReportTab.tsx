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
import { startOfYearInput, todayInput } from './dates';

export function ProfitabilityReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money } = useFormat();

  const [from, setFrom] = useState(startOfYearInput());
  const [to, setTo] = useState(todayInput());
  const [groupBy, setGroupBy] = useState('case');

  const report = useAsyncData(
    () => reportsService.profitability(labId, { from, to, groupBy }),
    [labId, from, to, groupBy],
  );

  const kpis = report.data?.kpis;
  const groups = report.data?.groups ?? [];
  const rows = report.data?.rows ?? [];

  const groupColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'groupKey', label: t('reports.profitability.columns.group') },
      { key: 'caseCount', label: t('reports.profitability.columns.cases'), align: 'center' },
      { key: 'revenue', label: t('reports.columns.revenue'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'materialCost', label: t('reports.profitability.columns.materialCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'laborCost', label: t('reports.profitability.columns.laborCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'totalCost', label: t('reports.profitability.columns.totalCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'profit', label: t('reports.columns.profit'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'margin', label: t('reports.columns.profitMargin'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
    ],
    [t, money],
  );

  const rowColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'caseNumber', label: t('reports.columns.caseNumber') },
      { key: 'clinicName', label: t('reports.columns.clinic') },
      { key: 'dentistName', label: t('reports.columns.dentist') },
      { key: 'status', label: t('reports.columns.status') },
      { key: 'totalPrice', label: t('reports.profitability.columns.price'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'materialCost', label: t('reports.profitability.columns.materialCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'laborCost', label: t('reports.profitability.columns.laborCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'totalCost', label: t('reports.profitability.columns.totalCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'profitMargin', label: t('reports.columns.profitMargin'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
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
            groupBy={groupBy}
            onGroupByChange={setGroupBy}
            groupByOptions={['case', 'clinic', 'product']}
            exportNode={
              <ExportButtons
                title={t('reports.profitability.title')}
                subtitle={`${from} → ${to}`}
                columns={groupColumns}
                rows={groups as unknown as Record<string, unknown>[]}
                fileName={t('reports.profitability.title')}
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
            <KpiCard label={t('reports.profitability.kpis.caseCount')} value={kpis.caseCount} />
            <KpiCard label={t('reports.profitability.kpis.revenue')} value={money(kpis.revenue)} />
            <KpiCard label={t('reports.profitability.kpis.materialCost')} value={money(kpis.materialCost)} />
            <KpiCard label={t('reports.profitability.kpis.laborCost')} value={money(kpis.laborCost)} />
            <KpiCard label={t('reports.profitability.kpis.totalCost')} value={money(kpis.totalCost)} />
            <KpiCard
              label={t('reports.profitability.kpis.profit')}
              value={money(kpis.profit)}
              tone={kpis.profit >= 0 ? 'success' : 'danger'}
            />
            <KpiCard
              label={t('reports.profitability.kpis.margin')}
              value={`${kpis.margin}%`}
              tone={kpis.margin >= 0 ? 'success' : 'danger'}
            />
          </KpiGrid>

          {groups.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {groupColumns.map((column) => (
                        <TableHead key={column.key}>{column.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {groups.map((row) => (
                      <TableRow key={row.groupKey}>
                        <TableCell className="font-medium">{row.groupKey}</TableCell>
                        <TableCell className="text-center">{row.caseCount}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.revenue)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.materialCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.laborCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalCost)}</TableCell>
                        <TableCell className={`text-end tabular-nums ${row.profit < 0 ? 'text-destructive' : ''}`}>
                          {money(row.profit)}
                        </TableCell>
                        <TableCell className="text-center">{row.margin.toFixed(1)}%</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {rows.length > 0 && (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {rowColumns.map((column) => (
                        <TableHead key={column.key}>{column.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((row) => (
                      <TableRow key={row.caseID}>
                        <TableCell className="font-medium">{row.caseNumber}</TableCell>
                        <TableCell>{row.clinicName}</TableCell>
                        <TableCell>{row.dentistName || '—'}</TableCell>
                        <TableCell>{row.status}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalPrice)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.materialCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.laborCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalCost)}</TableCell>
                        <TableCell className="text-center">{row.profitMargin.toFixed(1)}%</TableCell>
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
