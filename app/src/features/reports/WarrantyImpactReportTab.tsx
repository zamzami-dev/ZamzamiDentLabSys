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
import { startOfYearInput, todayInput } from './dates';

export function WarrantyImpactReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();

  const [from, setFrom] = useState(startOfYearInput());
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.warrantyImpact(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const policies = report.data?.policies ?? [];
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'caseNumber', label: t('reports.warrantyImpact.columns.case') },
      { key: 'clinicName', label: t('reports.warrantyImpact.columns.clinic') },
      { key: 'productName', label: t('reports.warrantyImpact.columns.product') },
      {
        key: 'requestDate',
        label: t('reports.warrantyImpact.columns.date'),
        align: 'center',
        format: (v) => date(String(v)),
      },
      { key: 'reason', label: t('reports.warrantyImpact.columns.reason') },
      { key: 'faultSide', label: t('reports.warrantyImpact.columns.faultSide') },
      {
        key: 'isCoveredByWarranty',
        label: t('reports.warrantyImpact.columns.covered'),
        align: 'center',
        format: (v) =>
          v ? t('reports.warrantyImpact.yes') : t('reports.warrantyImpact.no'),
      },
      { key: 'reworkCost', label: t('reports.warrantyImpact.columns.cost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'status', label: t('reports.warrantyImpact.columns.status') },
      {
        key: 'warrantyMonths',
        label: t('reports.warrantyImpact.columns.months'),
        align: 'center',
        format: (v) => (v == null ? '—' : String(v)),
      },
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
                title={t('reports.warrantyImpact.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.warrantyImpact.title')}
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
            <KpiCard label={t('reports.warrantyImpact.kpis.policies')} value={kpis.policies} />
            <KpiCard label={t('reports.warrantyImpact.kpis.covered')} value={kpis.coveredReworks} tone="success" />
            <KpiCard
              label={t('reports.warrantyImpact.kpis.uncovered')}
              value={kpis.uncoveredReworks}
              tone={kpis.uncoveredReworks > 0 ? 'warning' : 'muted'}
            />
            <KpiCard
              label={t('reports.warrantyImpact.kpis.coverageRate')}
              value={`${kpis.coverageRate.toFixed(1)}%`}
              tone={kpis.coverageRate >= 80 ? 'success' : 'default'}
            />
            <KpiCard label={t('reports.warrantyImpact.kpis.coveredCost')} value={money(kpis.coveredCost)} />
            <KpiCard label={t('reports.warrantyImpact.kpis.uncoveredCost')} value={money(kpis.uncoveredCost)} tone="danger" />
            <KpiCard label={t('reports.warrantyImpact.kpis.totalCost')} value={money(kpis.totalReworkCost)} />
            <KpiCard label={t('reports.warrantyImpact.kpis.cases')} value={kpis.affectedCases} />
          </KpiGrid>

          {policies.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.warrantyImpact.policiesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.warrantyImpact.policyColumns.policy')}</TableHead>
                      <TableHead>{t('reports.warrantyImpact.policyColumns.product')}</TableHead>
                      <TableHead className="text-center">{t('reports.warrantyImpact.policyColumns.months')}</TableHead>
                      <TableHead className="text-center">{t('reports.warrantyImpact.policyColumns.reworks')}</TableHead>
                      <TableHead className="text-center">{t('reports.warrantyImpact.policyColumns.covered')}</TableHead>
                      <TableHead className="text-end">{t('reports.warrantyImpact.policyColumns.coveredCost')}</TableHead>
                      <TableHead className="text-end">{t('reports.warrantyImpact.policyColumns.uncoveredCost')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {policies.map((policy) => (
                      <TableRow key={policy.policyID}>
                        <TableCell className="font-medium">#{policy.policyID}</TableCell>
                        <TableCell>{policy.productName}</TableCell>
                        <TableCell className="text-center">{policy.warrantyMonths}</TableCell>
                        <TableCell className="text-center">{policy.reworkCount}</TableCell>
                        <TableCell className="text-center">{policy.coveredCount}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(policy.coveredCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(policy.uncoveredCost)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {rows.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.warrantyImpact.rowsTitle')}</CardTitle></CardHeader>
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
                      <TableRow key={row.reworkID}>
                        <TableCell className="font-medium">{row.caseNumber}</TableCell>
                        <TableCell>{row.clinicName || '—'}</TableCell>
                        <TableCell>{row.productName || '—'}</TableCell>
                        <TableCell className="text-center">{date(row.requestDate)}</TableCell>
                        <TableCell>{row.reason}</TableCell>
                        <TableCell>{row.faultSide || '—'}</TableCell>
                        <TableCell className="text-center">
                          {row.isCoveredByWarranty
                            ? t('reports.warrantyImpact.yes')
                            : t('reports.warrantyImpact.no')}
                        </TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.reworkCost)}</TableCell>
                        <TableCell>{row.status}</TableCell>
                        <TableCell className="text-center">{row.warrantyMonths ?? '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.warrantyImpact.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.warrantyImpact.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.warrantyImpact.trendColumns.covered')}</TableHead>
                      <TableHead className="text-center">{t('reports.warrantyImpact.trendColumns.uncovered')}</TableHead>
                      <TableHead className="text-end">{t('reports.warrantyImpact.trendColumns.coveredCost')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.covered}</TableCell>
                        <TableCell className="text-center">{point.uncovered}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(point.coveredCost)}</TableCell>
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
