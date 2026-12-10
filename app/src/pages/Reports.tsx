import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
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
import { useAuth } from '@/auth/AuthContext';
import { hasPermission, isAdmin } from '@/auth/access';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { reportsService, balancesService } from '@/api/services';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ExportButtons } from '@/features/printing/ExportButtons';
import type { PrintColumn } from '@/features/printing/types';
import { CaseAgingReportTab } from '@/features/reports/CaseAgingReportTab';
import { ArAgingReportTab } from '@/features/reports/ArAgingReportTab';
import { ReworkReportTab } from '@/features/reports/ReworkReportTab';
import { QcReportTab } from '@/features/reports/QcReportTab';
import { WorkloadReportTab } from '@/features/reports/WorkloadReportTab';
import { OpsKpiReportTab } from '@/features/reports/OpsKpiReportTab';
import { ProfitabilityReportTab } from '@/features/reports/ProfitabilityReportTab';
import { ObligationsReportTab } from '@/features/reports/ObligationsReportTab';
import { InventoryUsageReportTab } from '@/features/reports/InventoryUsageReportTab';
import { ProcurementReportTab } from '@/features/reports/ProcurementReportTab';
import { CollectionsReportTab } from '@/features/reports/CollectionsReportTab';
import { CaseRequestsReportTab } from '@/features/reports/CaseRequestsReportTab';
import { CustodyReportTab } from '@/features/reports/CustodyReportTab';
import { AuditReportTab } from '@/features/reports/AuditReportTab';
import { UserActivityReportTab } from '@/features/reports/UserActivityReportTab';
import { NotificationHealthReportTab } from '@/features/reports/NotificationHealthReportTab';
import { DataQualityReportTab } from '@/features/reports/DataQualityReportTab';
import { SalaryAccrualReportTab } from '@/features/reports/SalaryAccrualReportTab';
import { WarrantyImpactReportTab } from '@/features/reports/WarrantyImpactReportTab';

function startOfYear(): string {
  return `${new Date().getFullYear()}-01-01`;
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

export default function Reports() {
  const { t } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;
  const canSeeFinancials = isAdmin(user) || hasPermission(user, 'reports.financial');
  const canSeeOperations = isAdmin(user) || hasPermission(user, 'reports.operations');
  const canSeeView = isAdmin(user) || hasPermission(user, 'reports.view');
  const defaultTab = canSeeFinancials ? 'revenue' : canSeeOperations ? 'caseAging' : 'technicians';

  const [from, setFrom] = useState(startOfYear());
  const [to, setTo] = useState(today());
  const [groupBy, setGroupBy] = useState('month');

  const revenue = useAsyncData(
    async () => reportsService.revenue(labId, from, to, groupBy),
    [labId, from, to, groupBy],
  );
  const clinicAR = useAsyncData(
    async () => reportsService.clinicAR(labId),
    [labId],
  );
  const technicianPerformance = useAsyncData(
    async () => reportsService.technicianPerformance(labId),
    [labId],
  );
  const balances = useAsyncData(
    async () => balancesService.overview(labId),
    [labId],
  );

  const revenueRows = revenue.data ?? [];
  const arRows = clinicAR.data ?? [];
  const techRows = technicianPerformance.data ?? [];

  const revenueColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'period', label: t('reports.columns.period') },
      { key: 'caseCount', label: t('reports.columns.caseCount'), align: 'center' },
      { key: 'revenue', label: t('reports.columns.revenue'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'cost', label: t('reports.columns.cost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'profit', label: t('reports.columns.profit'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'profitMargin', label: t('reports.columns.profitMargin'), align: 'center', format: (v) => `${Number(v).toFixed(2)}%` },
    ],
    [t, money],
  );

  const arColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'clinicName', label: t('reports.columns.clinic') },
      { key: 'paymentTerms', label: t('common.paymentTerms') },
      { key: 'totalInvoices', label: t('reports.columns.invoices'), align: 'center' },
      { key: 'totalBilled', label: t('reports.columns.billed'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'totalPaid', label: t('reports.columns.paid'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'outstandingBalance', label: t('reports.columns.outstanding'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'overdueAmount', label: t('reports.columns.overdue'), align: 'end', format: (v) => money(Number(v)) },
      {
        key: 'latestDueDate',
        label: t('reports.columns.latestDue'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
    ],
    [t, money, date],
  );

  const techColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'technicianName', label: t('reports.columns.technician') },
      { key: 'specialization', label: t('reports.columns.specialization') },
      { key: 'totalSteps', label: t('reports.columns.steps'), align: 'center' },
      { key: 'totalMinutes', label: t('reports.columns.minutes'), align: 'center' },
      { key: 'avgMinutesPerStep', label: t('reports.columns.avgMinutes'), align: 'center', format: (v) => (v == null ? '—' : Number(v).toFixed(1)) },
      { key: 'totalLaborCost', label: t('reports.columns.laborCost'), align: 'end', format: (v) => money(Number(v)) },
      { key: 'passedQC', label: t('reports.columns.passedQC'), align: 'center' },
      { key: 'failedQC', label: t('reports.columns.failedQC'), align: 'center' },
      { key: 'qcPassRate', label: t('reports.columns.qcPassRate'), align: 'center', format: (v) => `${Number(v).toFixed(1)}%` },
    ],
    [t, money],
  );

  const balanceRows = useMemo(() => {
    const o = balances.data;
    if (!o) return [];
    const summary = o.summary;
    return [
      { item: t('balances.cards.receivables'), value: summary?.totalReceivables ?? 0 },
      { item: t('balances.cards.payables'), value: summary?.totalPayables ?? 0 },
      { item: t('balances.cards.cashOnHand'), value: summary?.totalCashOnHand ?? 0 },
      { item: t('balances.cards.custodyOutstanding'), value: summary?.totalCustodyOutstanding ?? 0 },
      { item: t('balances.cards.salariesDue'), value: summary?.totalSalariesDue ?? 0 },
      { item: t('balances.cards.netPosition'), value: summary?.netPosition ?? 0 },
    ];
  }, [balances.data, t]);

  const balanceColumns: PrintColumn[] = useMemo(
    () => [
      { key: 'item', label: t('reports.columns.balanceItem') },
      { key: 'value', label: t('reports.columns.amount'), align: 'end', format: (v) => money(Number(v)) },
    ],
    [t, money],
  );

  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-2xl font-bold">{t('reports.title')}</h1>
        <p className="text-sm text-muted-foreground mt-1">{t('reports.subtitle')}</p>
      </div>

      <Tabs defaultValue={defaultTab} className="space-y-3">
        <TabsList className="flex-wrap">
          {canSeeFinancials && <TabsTrigger value="revenue">{t('reports.tabs.revenue')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="clinicAR">{t('reports.tabs.clinicAR')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="caseAging">{t('reports.tabs.caseAging')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="arAging">{t('reports.tabs.arAging')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="rework">{t('reports.tabs.rework')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="qc">{t('reports.tabs.qc')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="workload">{t('reports.tabs.workload')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="opsKpi">{t('reports.tabs.opsKpi')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="profitability">{t('reports.tabs.profitability')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="obligations">{t('reports.tabs.obligations')}</TabsTrigger>}
          {canSeeView && <TabsTrigger value="inventoryUsage">{t('reports.tabs.inventoryUsage')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="procurement">{t('reports.tabs.procurement')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="collections">{t('reports.tabs.collections')}</TabsTrigger>}
          {canSeeView && <TabsTrigger value="caseRequests">{t('reports.tabs.caseRequests')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="custody">{t('reports.tabs.custody')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="audit">{t('reports.tabs.audit')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="userActivity">{t('reports.tabs.userActivity')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="notificationHealth">{t('reports.tabs.notificationHealth')}</TabsTrigger>}
          {canSeeOperations && <TabsTrigger value="dataQuality">{t('reports.tabs.dataQuality')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="salaryAccrual">{t('reports.tabs.salaryAccrual')}</TabsTrigger>}
          {canSeeFinancials && <TabsTrigger value="warrantyImpact">{t('reports.tabs.warrantyImpact')}</TabsTrigger>}
          <TabsTrigger value="technicians">{t('reports.tabs.technicians')}</TabsTrigger>
          <TabsTrigger value="balances">{t('reports.tabs.balances')}</TabsTrigger>
        </TabsList>

        {canSeeFinancials && (
        <TabsContent value="revenue" className="space-y-3">
          <Card>
            <CardContent className="p-4">
              <div className="flex flex-wrap items-end gap-3">
                <div className="space-y-1">
                  <Label htmlFor="rev-from">{t('reports.from')}</Label>
                  <Input id="rev-from" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
                </div>
                <div className="space-y-1">
                  <Label htmlFor="rev-to">{t('reports.to')}</Label>
                  <Input id="rev-to" type="date" value={to} onChange={(e) => setTo(e.target.value)} />
                </div>
                <div className="space-y-1">
                  <Label htmlFor="rev-group">{t('reports.groupBy')}</Label>
                  <select
                    id="rev-group"
                    value={groupBy}
                    onChange={(e) => setGroupBy(e.target.value)}
                    className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    <option value="day">{t('reports.groupByOptions.day')}</option>
                    <option value="week">{t('reports.groupByOptions.week')}</option>
                    <option value="month">{t('reports.groupByOptions.month')}</option>
                    <option value="year">{t('reports.groupByOptions.year')}</option>
                  </select>
                </div>
                <div className="ms-auto">
                  <ExportButtons
                    title={t('reports.revenueTitle')}
                    subtitle={`${from} → ${to}`}
                    columns={revenueColumns}
                    rows={revenueRows as unknown as Record<string, unknown>[]}
                    fileName={t('reports.revenueTitle')}
                  />
                </div>
              </div>
            </CardContent>
          </Card>

          {revenue.loading && <LoadingState />}
          {revenue.error && <ErrorState message={revenue.error} onRetry={revenue.reload} />}
          {!revenue.loading && !revenue.error && revenueRows.length === 0 && <EmptyState />}
          {!revenue.loading && !revenue.error && revenueRows.length > 0 && (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {revenueColumns.map((c) => (
                        <TableHead key={c.key}>{c.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {revenueRows.map((row, idx) => (
                      <TableRow key={`${row.period}-${idx}`}>
                        <TableCell>{row.period}</TableCell>
                        <TableCell className="text-center">{row.caseCount}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.revenue)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.cost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.profit)}</TableCell>
                        <TableCell className="text-center">{row.profitMargin.toFixed(2)}%</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>
        )}

        {canSeeFinancials && (
        <TabsContent value="clinicAR" className="space-y-3">
          <div className="flex justify-end">
            <ExportButtons
              title={t('reports.clinicARTitle')}
              columns={arColumns}
              rows={arRows as unknown as Record<string, unknown>[]}
              fileName={t('reports.clinicARTitle')}
            />
          </div>
          {clinicAR.loading && <LoadingState />}
          {clinicAR.error && <ErrorState message={clinicAR.error} onRetry={clinicAR.reload} />}
          {!clinicAR.loading && !clinicAR.error && arRows.length === 0 && <EmptyState />}
          {!clinicAR.loading && !clinicAR.error && arRows.length > 0 && (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {arColumns.map((c) => (
                        <TableHead key={c.key}>{c.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {arRows.map((row) => (
                      <TableRow key={row.clinicID}>
                        <TableCell>{row.clinicName}</TableCell>
                        <TableCell>{row.paymentTerms || '—'}</TableCell>
                        <TableCell className="text-center">{row.totalInvoices}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalBilled)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalPaid)}</TableCell>
                        <TableCell className="text-end tabular-nums font-medium">{money(row.outstandingBalance)}</TableCell>
                        <TableCell className="text-end tabular-nums text-destructive">{money(row.overdueAmount)}</TableCell>
                        <TableCell className="text-center">{row.latestDueDate ? date(row.latestDueDate) : '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="caseAging" className="space-y-3">
            <CaseAgingReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="arAging" className="space-y-3">
            <ArAgingReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="rework" className="space-y-3">
            <ReworkReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="qc" className="space-y-3">
            <QcReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="workload" className="space-y-3">
            <WorkloadReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="opsKpi" className="space-y-3">
            <OpsKpiReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="profitability" className="space-y-3">
            <ProfitabilityReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="obligations" className="space-y-3">
            <ObligationsReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeView && (
          <TabsContent value="inventoryUsage" className="space-y-3">
            <InventoryUsageReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="procurement" className="space-y-3">
            <ProcurementReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="collections" className="space-y-3">
            <CollectionsReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeView && (
          <TabsContent value="caseRequests" className="space-y-3">
            <CaseRequestsReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="custody" className="space-y-3">
            <CustodyReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="audit" className="space-y-3">
            <AuditReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="userActivity" className="space-y-3">
            <UserActivityReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="notificationHealth" className="space-y-3">
            <NotificationHealthReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeOperations && (
          <TabsContent value="dataQuality" className="space-y-3">
            <DataQualityReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="salaryAccrual" className="space-y-3">
            <SalaryAccrualReportTab labId={labId} />
          </TabsContent>
        )}

        {canSeeFinancials && (
          <TabsContent value="warrantyImpact" className="space-y-3">
            <WarrantyImpactReportTab labId={labId} />
          </TabsContent>
        )}

        <TabsContent value="technicians" className="space-y-3">
          <div className="flex justify-end">
            <ExportButtons
              title={t('reports.techniciansTitle')}
              columns={techColumns}
              rows={techRows as unknown as Record<string, unknown>[]}
              fileName={t('reports.techniciansTitle')}
            />
          </div>
          {technicianPerformance.loading && <LoadingState />}
          {technicianPerformance.error && (
            <ErrorState message={technicianPerformance.error} onRetry={technicianPerformance.reload} />
          )}
          {!technicianPerformance.loading && !technicianPerformance.error && techRows.length === 0 && <EmptyState />}
          {!technicianPerformance.loading && !technicianPerformance.error && techRows.length > 0 && (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {techColumns.map((c) => (
                        <TableHead key={c.key}>{c.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {techRows.map((row) => (
                      <TableRow key={row.technicianID}>
                        <TableCell>{row.technicianName}</TableCell>
                        <TableCell>{row.specialization || '—'}</TableCell>
                        <TableCell className="text-center">{row.totalSteps}</TableCell>
                        <TableCell className="text-center">{row.totalMinutes ?? '—'}</TableCell>
                        <TableCell className="text-center">{row.avgMinutesPerStep == null ? '—' : row.avgMinutesPerStep.toFixed(1)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.totalLaborCost)}</TableCell>
                        <TableCell className="text-center">{row.passedQC}</TableCell>
                        <TableCell className="text-center">{row.failedQC}</TableCell>
                        <TableCell className="text-center">{row.qcPassRate.toFixed(1)}%</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>

        <TabsContent value="balances" className="space-y-3">
          <div className="flex justify-end">
            <ExportButtons
              title={t('reports.balancesTitle')}
              columns={balanceColumns}
              rows={balanceRows}
              fileName={t('reports.balancesTitle')}
            />
          </div>
          {balances.loading && <LoadingState />}
          {balances.error && <ErrorState message={balances.error} onRetry={balances.reload} />}
          {!balances.loading && !balances.error && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.balancesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      {balanceColumns.map((c) => (
                        <TableHead key={c.key}>{c.label}</TableHead>
                      ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {balanceRows.map((row) => (
                      <TableRow key={row.item}>
                        <TableCell>{row.item}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(row.value)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>
      </Tabs>
    </div>
  );
}
