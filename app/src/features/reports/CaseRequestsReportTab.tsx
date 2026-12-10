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

export function CaseRequestsReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(30));
  const [to, setTo] = useState(todayInput());

  const report = useAsyncData(
    () => reportsService.caseRequests(labId, { from, to }),
    [labId, from, to],
  );

  const kpis = report.data?.kpis;
  const trend = report.data?.trend ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'requestNumber', label: t('reports.caseRequests.columns.number') },
      { key: 'clinicName', label: t('reports.caseRequests.columns.clinic') },
      { key: 'dentistName', label: t('reports.caseRequests.columns.dentist') },
      { key: 'submittedAt', label: t('reports.caseRequests.columns.submitted'), align: 'center', format: (v) => date(String(v)) },
      { key: 'dueDate', label: t('reports.caseRequests.columns.dueDate'), align: 'center', format: (v) => date(String(v)) },
      { key: 'status', label: t('reports.columns.status'), format: (v) => t(`reports.caseRequests.statuses.${String(v)}`) },
      { key: 'reviewedAt', label: t('reports.caseRequests.columns.reviewed'), align: 'center', format: (v) => (v ? date(String(v)) : '—') },
      { key: 'responseHours', label: t('reports.caseRequests.columns.responseHours'), align: 'center' },
      {
        key: 'converted',
        label: t('reports.caseRequests.columns.converted'),
        align: 'center',
        format: (v) => (v ? t('reports.caseRequests.convertedYes') : t('reports.caseRequests.convertedNo')),
      },
      { key: 'caseNumber', label: t('reports.caseRequests.columns.caseNumber') },
      { key: 'rejectionReason', label: t('reports.caseRequests.columns.rejectionReason') },
    ],
    [t, date],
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
                title={t('reports.caseRequests.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.caseRequests.title')}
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
            <KpiCard label={t('reports.caseRequests.kpis.total')} value={kpis.totalRequests} />
            <KpiCard label={t('reports.caseRequests.kpis.pending')} value={kpis.pending} tone="warning" />
            <KpiCard label={t('reports.caseRequests.kpis.accepted')} value={kpis.accepted} tone="success" />
            <KpiCard label={t('reports.caseRequests.kpis.rejected')} value={kpis.rejected} tone="danger" />
            <KpiCard label={t('reports.caseRequests.kpis.converted')} value={kpis.converted} />
            <KpiCard label={t('reports.caseRequests.kpis.conversionRate')} value={`${kpis.conversionRate}%`} />
            <KpiCard
              label={t('reports.caseRequests.kpis.avgResponse')}
              value={`${kpis.avgResponseHours} ${t('reports.units.hours')}`}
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
                      <TableRow key={row.caseRequestID}>
                        <TableCell className="font-medium">{row.requestNumber}</TableCell>
                        <TableCell>{row.clinicName}</TableCell>
                        <TableCell>{row.dentistName || '—'}</TableCell>
                        <TableCell className="text-center">{date(row.submittedAt)}</TableCell>
                        <TableCell className="text-center">{date(row.dueDate)}</TableCell>
                        <TableCell>{t(`reports.caseRequests.statuses.${row.status}`)}</TableCell>
                        <TableCell className="text-center">{row.reviewedAt ? date(row.reviewedAt) : '—'}</TableCell>
                        <TableCell className="text-center">{row.responseHours ?? '—'}</TableCell>
                        <TableCell className="text-center">
                          {row.converted ? t('reports.caseRequests.convertedYes') : t('reports.caseRequests.convertedNo')}
                        </TableCell>
                        <TableCell>{row.caseNumber || '—'}</TableCell>
                        <TableCell>{row.rejectionReason || '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {trend.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.caseRequests.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.caseRequests.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.caseRequests.trendColumns.submitted')}</TableHead>
                      <TableHead className="text-center">{t('reports.caseRequests.trendColumns.accepted')}</TableHead>
                      <TableHead className="text-center">{t('reports.caseRequests.trendColumns.rejected')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.submitted}</TableCell>
                        <TableCell className="text-center">{point.accepted}</TableCell>
                        <TableCell className="text-center">{point.rejected}</TableCell>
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
