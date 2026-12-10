import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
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
import { reportsService, clinicsService, techniciansService } from '@/api/services';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { ReportFilters } from './ReportFilters';
import { KpiCard, KpiGrid } from './KpiCard';
import { daysAgoInput, todayInput } from './dates';

const STATUS_OPTIONS = ['Received', 'InProgress', 'QC', 'Ready', 'Rework'];

export function CaseAgingReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date, number } = useFormat();

  const [from, setFrom] = useState(daysAgoInput(90));
  const [to, setTo] = useState(todayInput());
  const [status, setStatus] = useState('');
  const [overdueOnly, setOverdueOnly] = useState(false);
  const [clinicId, setClinicId] = useState('');
  const [technicianId, setTechnicianId] = useState('');

  const clinics = useAsyncData(() => clinicsService.list(labId), [labId]);
  const technicians = useAsyncData(() => techniciansService.list(labId), [labId]);

  const report = useAsyncData(
    () =>
      reportsService.caseAging(labId, {
        from,
        to,
        status: status || undefined,
        overdueOnly,
        clinicId: clinicId ? Number(clinicId) : undefined,
        technicianId: technicianId ? Number(technicianId) : undefined,
      }),
    [labId, from, to, status, overdueOnly, clinicId, technicianId],
  );

  const kpis = report.data?.kpis;
  const buckets = report.data?.buckets ?? [];
  const rows = report.data?.rows ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'caseNumber', label: t('reports.columns.caseNumber') },
      { key: 'clinicName', label: t('reports.columns.clinic') },
      { key: 'dentistName', label: t('reports.columns.dentist') },
      { key: 'status', label: t('reports.columns.status'), format: (v) => t(`reports.caseAging.statuses.${v}`, String(v)) },
      { key: 'priority', label: t('reports.columns.priority'), format: (v) => t(`reports.priorities.${String(v).toLowerCase()}`, String(v)) },
      { key: 'currentStage', label: t('reports.columns.currentStage') },
      { key: 'currentTechnician', label: t('reports.columns.technician') },
      { key: 'receivedDate', label: t('reports.columns.receivedDate'), align: 'center', format: (v) => (v ? date(String(v)) : '—') },
      { key: 'dueDate', label: t('reports.columns.dueDate'), align: 'center', format: (v) => (v ? date(String(v)) : '—') },
      { key: 'daysInPipeline', label: t('reports.columns.daysInPipeline'), align: 'center' },
      { key: 'daysOverdue', label: t('reports.columns.daysOverdue'), align: 'center' },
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
            extra={
              <>
                <div className="space-y-1">
                  <Label htmlFor="aging-status">{t('reports.columns.status')}</Label>
                  <select
                    id="aging-status"
                    value={status}
                    onChange={(e) => setStatus(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="">{t('reports.filters.allStatuses')}</option>
                    {STATUS_OPTIONS.map((option) => (
                      <option key={option} value={option}>
                        {t(`reports.caseAging.statuses.${option}`, option)}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="aging-clinic">{t('reports.columns.clinic')}</Label>
                  <select
                    id="aging-clinic"
                    value={clinicId}
                    onChange={(e) => setClinicId(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="">{t('reports.filters.allClinics')}</option>
                    {(clinics.data ?? []).map((clinic) => (
                      <option key={clinic.clinicID} value={clinic.clinicID}>
                        {clinic.clinicName}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="aging-technician">{t('reports.columns.technician')}</Label>
                  <select
                    id="aging-technician"
                    value={technicianId}
                    onChange={(e) => setTechnicianId(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="">{t('reports.filters.allTechnicians')}</option>
                    {(technicians.data ?? []).map((technician) => (
                      <option key={technician.technicianID} value={technician.technicianID}>
                        {technician.fullName}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="flex items-center gap-2 pb-2">
                  <Checkbox
                    id="aging-overdue"
                    checked={overdueOnly}
                    onCheckedChange={(value) => setOverdueOnly(Boolean(value))}
                  />
                  <Label htmlFor="aging-overdue">{t('reports.filters.overdueOnly')}</Label>
                </div>
              </>
            }
            exportNode={
              <ExportButtons
                title={t('reports.caseAging.title')}
                subtitle={`${from} → ${to}`}
                columns={columns}
                rows={rows as unknown as Record<string, unknown>[]}
                fileName={t('reports.caseAging.title')}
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
            <KpiCard label={t('reports.caseAging.kpis.total')} value={number(kpis.totalCases)} />
            <KpiCard label={t('reports.caseAging.kpis.wip')} value={number(kpis.wip)} />
            <KpiCard
              label={t('reports.caseAging.kpis.overdue')}
              value={number(kpis.overdue)}
              tone={kpis.overdue > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.caseAging.kpis.dueToday')} value={number(kpis.dueToday)} tone="warning" />
            <KpiCard label={t('reports.caseAging.kpis.delivered')} value={number(kpis.delivered)} />
            <KpiCard label={t('reports.caseAging.kpis.avgAge')} value={`${kpis.avgAgeDays}`} hint={t('reports.units.days')} />
            <KpiCard
              label={t('reports.caseAging.kpis.avgOverdue')}
              value={`${kpis.avgOverdueDays}`}
              hint={t('reports.units.days')}
              tone={kpis.avgOverdueDays > 0 ? 'warning' : 'default'}
            />
            <KpiCard
              label={t('reports.caseAging.kpis.onTimeRate')}
              value={`${kpis.onTimeRate}%`}
              tone={kpis.onTimeRate >= 90 ? 'success' : 'warning'}
            />
          </KpiGrid>

          <Card>
            <CardContent className="p-4">
              <p className="mb-3 text-sm font-medium">{t('reports.caseAging.bucketsTitle')}</p>
              <div className="grid grid-cols-2 gap-2 md:grid-cols-5">
                {buckets.map((bucket) => (
                  <div key={bucket.key} className="rounded-md border border-border p-3 text-center">
                    <p className="text-xs text-muted-foreground">
                      {t(`reports.caseAging.buckets.${bucket.key}`, bucket.key)}
                    </p>
                    <p className="mt-1 text-xl font-semibold tabular-nums">{bucket.count}</p>
                  </div>
                ))}
              </div>
            </CardContent>
          </Card>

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
                      <TableRow key={row.caseID}>
                        <TableCell className="font-medium">{row.caseNumber}</TableCell>
                        <TableCell>{row.clinicName}</TableCell>
                        <TableCell>{row.dentistName || '—'}</TableCell>
                        <TableCell>{t(`reports.caseAging.statuses.${row.status}`, row.status)}</TableCell>
                        <TableCell>{t(`reports.priorities.${row.priority.toLowerCase()}`, row.priority)}</TableCell>
                        <TableCell>{row.currentStage || '—'}</TableCell>
                        <TableCell>{row.currentTechnician || '—'}</TableCell>
                        <TableCell className="text-center">{date(row.receivedDate)}</TableCell>
                        <TableCell className="text-center">{date(row.dueDate)}</TableCell>
                        <TableCell className="text-center tabular-nums">{row.daysInPipeline}</TableCell>
                        <TableCell
                          className={
                            row.daysOverdue > 0
                              ? 'text-center font-medium tabular-nums text-destructive'
                              : 'text-center tabular-nums'
                          }
                        >
                          {row.daysOverdue}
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
