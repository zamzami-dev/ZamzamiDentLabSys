import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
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
import { KpiCard, KpiGrid } from './KpiCard';

export function NotificationHealthReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date, dateTime } = useFormat();

  const report = useAsyncData(() => reportsService.notificationHealth(labId), [labId]);

  const kpis = report.data?.kpis;
  const types = report.data?.types ?? [];
  const rules = report.data?.rules ?? [];
  const trend = report.data?.trend ?? [];

  const columns: PrintColumn[] = useMemo(
    () => [
      { key: 'name', label: t('reports.notificationHealth.ruleColumns.rule') },
      { key: 'type', label: t('reports.notificationHealth.ruleColumns.type') },
      {
        key: 'isActive',
        label: t('reports.notificationHealth.ruleColumns.active'),
        align: 'center',
        format: (v) => (v ? t('reports.notificationHealth.yes') : t('reports.notificationHealth.no')),
      },
      {
        key: 'isCritical',
        label: t('reports.notificationHealth.ruleColumns.critical'),
        align: 'center',
        format: (v) => (v ? t('reports.notificationHealth.yes') : t('reports.notificationHealth.no')),
      },
      { key: 'channels', label: t('reports.notificationHealth.ruleColumns.channels') },
      { key: 'targetCount', label: t('reports.notificationHealth.ruleColumns.targets'), align: 'center' },
      { key: 'notificationCount', label: t('reports.notificationHealth.ruleColumns.notifications'), align: 'center' },
      { key: 'unreadCount', label: t('reports.notificationHealth.ruleColumns.unread'), align: 'center' },
      {
        key: 'lastSentAt',
        label: t('reports.notificationHealth.ruleColumns.lastSent'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
    ],
    [t, date],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="flex flex-wrap items-end gap-3 p-4">
          <div className="space-y-1">
            <p className="text-xs text-muted-foreground">{t('reports.notificationHealth.generatedAt')}</p>
            <p className="text-sm font-medium">
              {report.data ? dateTime(report.data.generatedAt) : '—'}
            </p>
          </div>
          <div className="ms-auto flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => void report.reload()} disabled={report.loading}>
              {t('reports.notificationHealth.refresh')}
            </Button>
            <ExportButtons
              title={t('reports.notificationHealth.title')}
              subtitle={report.data ? dateTime(report.data.generatedAt) : undefined}
              columns={columns}
              rows={rules as unknown as Record<string, unknown>[]}
              fileName={t('reports.notificationHealth.title')}
            />
          </div>
        </CardContent>
      </Card>

      {report.error && <ErrorState message={report.error} onRetry={report.reload} />}
      {report.loading && <LoadingState />}

      {!report.loading && !report.error && kpis && (
        <>
          <KpiGrid>
            <KpiCard label={t('reports.notificationHealth.kpis.total')} value={kpis.totalNotifications} />
            <KpiCard label={t('reports.notificationHealth.kpis.unread')} value={kpis.unread} tone="warning" />
            <KpiCard label={t('reports.notificationHealth.kpis.read')} value={kpis.read} tone="success" />
            <KpiCard
              label={t('reports.notificationHealth.kpis.unreadRate')}
              value={`${kpis.unreadRate.toFixed(1)}%`}
              tone={kpis.unreadRate > 50 ? 'danger' : 'default'}
            />
            <KpiCard label={t('reports.notificationHealth.kpis.last30')} value={kpis.last30Days} />
            <KpiCard
              label={t('reports.notificationHealth.kpis.staleUnread')}
              value={kpis.staleUnread}
              tone={kpis.staleUnread > 0 ? 'danger' : 'success'}
            />
            <KpiCard label={t('reports.notificationHealth.kpis.activeRules')} value={kpis.activeRules} tone="success" />
            <KpiCard label={t('reports.notificationHealth.kpis.inactiveRules')} value={kpis.inactiveRules} tone="muted" />
            <KpiCard
              label={t('reports.notificationHealth.kpis.noTargets')}
              value={kpis.rulesWithoutTargets}
              tone={kpis.rulesWithoutTargets > 0 ? 'warning' : 'success'}
            />
          </KpiGrid>

          <div className="grid gap-3 lg:grid-cols-2">
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.notificationHealth.typesTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.notificationHealth.columns.type')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.columns.total')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.columns.unread')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.columns.read')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.columns.lastSent')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {types.map((item) => (
                      <TableRow key={item.type}>
                        <TableCell className="font-medium">{item.type}</TableCell>
                        <TableCell className="text-center">{item.total}</TableCell>
                        <TableCell className="text-center">{item.unread}</TableCell>
                        <TableCell className="text-center">{item.read}</TableCell>
                        <TableCell className="text-center">
                          {item.lastSentAt ? date(item.lastSentAt) : '—'}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.notificationHealth.trendTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.notificationHealth.trendColumns.period')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.trendColumns.sent')}</TableHead>
                      <TableHead className="text-center">{t('reports.notificationHealth.trendColumns.read')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {trend.map((point) => (
                      <TableRow key={point.period}>
                        <TableCell>{point.period}</TableCell>
                        <TableCell className="text-center">{point.sent}</TableCell>
                        <TableCell className="text-center">{point.read}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          </div>

          {rules.length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.notificationHealth.rulesTitle')}</CardTitle></CardHeader>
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
                    {rules.map((rule) => (
                      <TableRow key={rule.ruleID}>
                        <TableCell className="font-medium">{rule.name}</TableCell>
                        <TableCell>{rule.type}</TableCell>
                        <TableCell className="text-center">
                          {rule.isActive ? t('reports.notificationHealth.yes') : t('reports.notificationHealth.no')}
                        </TableCell>
                        <TableCell className="text-center">
                          {rule.isCritical ? t('reports.notificationHealth.yes') : t('reports.notificationHealth.no')}
                        </TableCell>
                        <TableCell>{rule.channels || '—'}</TableCell>
                        <TableCell className="text-center">{rule.targetCount}</TableCell>
                        <TableCell className="text-center">{rule.notificationCount}</TableCell>
                        <TableCell className="text-center">{rule.unreadCount}</TableCell>
                        <TableCell className="text-center">
                          {rule.lastSentAt ? date(rule.lastSentAt) : '—'}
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
