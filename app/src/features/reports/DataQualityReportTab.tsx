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

const SEVERITY_CLASSES: Record<string, string> = {
  critical: 'bg-red-100 text-red-800',
  warning: 'bg-amber-100 text-amber-800',
  info: 'bg-blue-100 text-blue-800',
};

export function DataQualityReportTab({ labId }: { labId: number }) {
  const { t } = useTranslation();
  const { date, dateTime } = useFormat();

  const report = useAsyncData(() => reportsService.dataQuality(labId), [labId]);

  const kpis = report.data?.kpis;
  const checks = report.data?.checks ?? [];
  const rows = report.data?.rows ?? [];

  const severityLabel = (severity: string) => t(`reports.dataQuality.severities.${severity}`);
  const checkLabel = (key: string) => t(`reports.dataQuality.checks.${key}`);

  const columns: PrintColumn[] = useMemo(
    () => [
      {
        key: 'severity',
        label: t('reports.dataQuality.checkColumns.severity'),
        format: (v) => severityLabel(String(v)),
      },
      { key: 'area', label: t('reports.dataQuality.columns.area') },
      { key: 'entityType', label: t('reports.dataQuality.columns.entity') },
      { key: 'reference', label: t('reports.dataQuality.columns.reference') },
      { key: 'description', label: t('reports.dataQuality.columns.description') },
      {
        key: 'detectedAt',
        label: t('reports.dataQuality.columns.detected'),
        align: 'center',
        format: (v) => (v ? date(String(v)) : '—'),
      },
    ],
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [t, date],
  );

  return (
    <div className="space-y-3">
      <Card>
        <CardContent className="flex flex-wrap items-end gap-3 p-4">
          <div className="space-y-1">
            <p className="text-xs text-muted-foreground">{t('reports.dataQuality.generatedAt')}</p>
            <p className="text-sm font-medium">
              {report.data ? dateTime(report.data.generatedAt) : '—'}
            </p>
          </div>
          <div className="ms-auto flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => void report.reload()} disabled={report.loading}>
              {t('reports.dataQuality.refresh')}
            </Button>
            <ExportButtons
              title={t('reports.dataQuality.title')}
              subtitle={report.data ? dateTime(report.data.generatedAt) : undefined}
              columns={columns}
              rows={rows as unknown as Record<string, unknown>[]}
              fileName={t('reports.dataQuality.title')}
            />
          </div>
        </CardContent>
      </Card>

      {report.error && <ErrorState message={report.error} onRetry={report.reload} />}
      {report.loading && <LoadingState />}

      {!report.loading && !report.error && kpis && (
        <>
          <KpiGrid>
            <KpiCard label={t('reports.dataQuality.kpis.total')} value={kpis.totalIssues} />
            <KpiCard
              label={t('reports.dataQuality.kpis.critical')}
              value={kpis.critical}
              tone={kpis.critical > 0 ? 'danger' : 'success'}
            />
            <KpiCard
              label={t('reports.dataQuality.kpis.warning')}
              value={kpis.warning}
              tone={kpis.warning > 0 ? 'warning' : 'success'}
            />
            <KpiCard label={t('reports.dataQuality.kpis.info')} value={kpis.info} tone="muted" />
            <KpiCard label={t('reports.dataQuality.kpis.passed')} value={kpis.passedChecks} tone="success" />
            <KpiCard label={t('reports.dataQuality.kpis.checks')} value={kpis.totalChecks} />
          </KpiGrid>

          {checks.length > 0 && (
            <Card>
              <CardHeader><CardTitle className="text-base">{t('reports.dataQuality.checksTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.dataQuality.checkColumns.check')}</TableHead>
                      <TableHead>{t('reports.dataQuality.checkColumns.severity')}</TableHead>
                      <TableHead className="text-end">{t('reports.dataQuality.checkColumns.count')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {checks.map((check) => (
                      <TableRow key={check.key}>
                        <TableCell>{checkLabel(check.key)}</TableCell>
                        <TableCell>
                          <span
                            className={`rounded px-1.5 py-0.5 text-[10px] font-medium ${SEVERITY_CLASSES[check.severity] ?? 'bg-muted text-muted-foreground'}`}
                          >
                            {severityLabel(check.severity)}
                          </span>
                        </TableCell>
                        <TableCell className="text-end tabular-nums">{check.count}</TableCell>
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
              <CardHeader><CardTitle className="text-base">{t('reports.dataQuality.rowsTitle')}</CardTitle></CardHeader>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('reports.dataQuality.checkColumns.check')}</TableHead>
                      <TableHead>{t('reports.dataQuality.checkColumns.severity')}</TableHead>
                      {columns
                        .filter((column) => column.key !== 'severity')
                        .map((column) => (
                          <TableHead key={column.key}>{column.label}</TableHead>
                        ))}
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((row) => (
                      <TableRow key={`${row.key}-${row.entityType}-${row.entityID}`}>
                        <TableCell className="font-medium">{checkLabel(row.key)}</TableCell>
                        <TableCell>
                          <span
                            className={`rounded px-1.5 py-0.5 text-[10px] font-medium ${SEVERITY_CLASSES[row.severity] ?? 'bg-muted text-muted-foreground'}`}
                          >
                            {severityLabel(row.severity)}
                          </span>
                        </TableCell>
                        <TableCell>{row.area}</TableCell>
                        <TableCell>{row.entityType}</TableCell>
                        <TableCell>{row.reference || '—'}</TableCell>
                        <TableCell className="max-w-80 truncate text-xs text-muted-foreground">
                          {row.description}
                        </TableCell>
                        <TableCell className="text-center">{row.detectedAt ? date(row.detectedAt) : '—'}</TableCell>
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
