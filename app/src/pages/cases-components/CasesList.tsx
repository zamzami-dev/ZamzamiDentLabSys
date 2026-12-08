import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { cn } from '@/lib/utils';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { useAuth } from '@/auth/AuthContext';
import { hasPermission } from '@/auth/access';
import { casesService } from '@/api/services';
import { mapCaseListItem, localizedText } from '@/api/mappers';
import { CASE_STATUS_NUM } from '@/api/mappers';

import type { Case, CaseStatus } from '@/types';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import {
  Plus,
  Search,
  Filter,
  Eye,
  Clock,
  CheckCircle,
  PauseCircle,
  QrCode,
  PackageCheck,
  XCircle,
} from 'lucide-react';

const statusConfig: Record<CaseStatus, { color: string; icon: typeof CheckCircle }> = {
  received: { color: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400', icon: PackageCheck },
  inProgress: { color: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400', icon: Clock },
  onHold: { color: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400', icon: PauseCircle },
  qc: { color: 'bg-purple-100 text-purple-700 dark:bg-purple-900/30 dark:text-purple-400', icon: QrCode },
  completed: { color: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400', icon: CheckCircle },
  delivered: { color: 'bg-cyan-100 text-cyan-700 dark:bg-cyan-900/30 dark:text-cyan-400', icon: PackageCheck },
  cancelled: { color: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-400', icon: XCircle },
};

const priorityColors = {
  low: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-400',
  normal: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  high: 'bg-orange-100 text-orange-700 dark:bg-orange-900/30 dark:text-orange-400',
  urgent: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
};

interface CasesListProps {
  onNewCase: () => void;
  onViewCase: (caseItem: Case) => void;
  onDeleteCase: (caseItem: Case) => void;
  onStatusChange: (caseItem: Case, newStatus: CaseStatus) => void;
  labId: number;
}

export function CasesList({
  onNewCase,
  onViewCase,
  onDeleteCase,
  onStatusChange,
  labId,
}: CasesListProps) {
  const { t, i18n } = useTranslation();
  const { date } = useFormat();
  const { user } = useAuth();
  const canDeleteCases = hasPermission(user, 'cases.delete');
  const canCreateCases = hasPermission(user, 'cases.create');
  const canUpdateCases = hasPermission(user, 'cases.update');
  const canDeliverCases = hasPermission(user, 'delivery.update');
  const canChangeStatus = canUpdateCases || canDeliverCases;

  // Drivers without cases.update may only confirm delivery, so they get a single option.
  const statusOptions = (Object.keys(statusConfig) as CaseStatus[]).filter((status) => {
    if (status === 'delivered') return canDeliverCases;
    return canUpdateCases;
  });

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<CaseStatus | 'all'>('all');
  const [statusUpdatingId, setStatusUpdatingId] = useState<number | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Case | null>(null);
  const [deleting, setDeleting] = useState(false);

  const { data, loading, error, reload } = useAsyncData<Case[]>(
    async () => {
      const result = await casesService.list(labId, {
        status: statusFilter === 'all' ? undefined : CASE_STATUS_NUM[statusFilter],
        pageSize: 100,
      });
      return result.items.map(mapCaseListItem);
    },
    [labId, statusFilter],
  );

  const cases = data ?? [];
  const filteredCases = cases.filter((c) => {
    const searchLower = search.toLowerCase();
    return (
      search === '' ||
      (c.caseNumber?.toLowerCase() || '').includes(searchLower) ||
      (c.patientName?.toLowerCase() || '').includes(searchLower) ||
      (c.patientNameAr?.toLowerCase() || '').includes(searchLower) ||
      (c.dentistName?.toLowerCase() || '').includes(searchLower)
    );
  });

  const statusTabs: { value: CaseStatus | 'all'; label: string }[] = [
    { value: 'all', label: t('common.all') },
    { value: 'received', label: t('cases.statuses.received') },
    { value: 'inProgress', label: t('cases.statuses.inProgress') },
    { value: 'onHold', label: t('cases.statuses.onHold') },
    { value: 'qc', label: t('cases.statuses.qc') },
    { value: 'completed', label: t('cases.statuses.completed') },
    { value: 'delivered', label: t('cases.statuses.delivered') },
  ];

  const handleStatusChange = async (caseItem: Case, newStatus: CaseStatus) => {
    setStatusUpdatingId(caseItem.id);
    try {
      await onStatusChange(caseItem, newStatus);
      await reload();
    } finally {
      setStatusUpdatingId(null);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await onDeleteCase(deleteTarget);
      setDeleteTarget(null);
      await reload();
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('cases.title')}</h1>
        {canCreateCases && (
          <Button onClick={onNewCase}>
            <Plus className="w-4 h-4 me-2" />
            {t('cases.newCase')}
          </Button>
        )}
      </div>

      {/* Filters */}
      <Card>
        <CardContent className="p-4">
          <div className="flex items-center gap-4">
            <div className="relative flex-1 max-w-sm">
              <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                placeholder={t('cases.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className="ps-10"
              />
            </div>
            <Button variant="outline" size="icon">
              <Filter className="w-4 h-4" />
            </Button>
          </div>
        </CardContent>
      </Card>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}

      {!loading && !error && (
        <Tabs value={statusFilter} onValueChange={(v) => setStatusFilter(v as CaseStatus | 'all')}>
          <TabsList className="mb-4 flex flex-wrap h-auto">
            {statusTabs.map((tab) => (
              <TabsTrigger key={tab.value} value={tab.value} className="text-xs">
                {tab.label}
              </TabsTrigger>
            ))}
          </TabsList>

          <TabsContent value={statusFilter}>
            <Card>
              <CardContent className="p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead className="text-start">{t('cases.caseNumber')}</TableHead>
                      <TableHead className="text-start">{t('cases.patient')}</TableHead>
                      <TableHead className="text-start">{t('cases.dentist')}</TableHead>
                      <TableHead className="text-start">{t('cases.product')}</TableHead>
                      <TableHead className="text-start">{t('cases.status')}</TableHead>
                      <TableHead className="text-start">{t('cases.priority')}</TableHead>
                      <TableHead className="text-start">{t('cases.receivedDate')}</TableHead>
                      <TableHead className="text-start">{t('cases.dueDate')}</TableHead>
                      <TableHead className="text-start">{t('cases.deliveredDate')}</TableHead>
                      <TableHead className="text-start">{t('cases.actions')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {filteredCases.length === 0 ? (
                      <TableRow>
                        <TableCell colSpan={10} className="text-center py-8 text-muted-foreground">
                          {t('common.noData')}
                        </TableCell>
                      </TableRow>
                    ) : (
                      filteredCases.map((c) => {
                        const StatusIcon = statusConfig[c.status].icon;
                        return (
                          <TableRow key={c.id}>
                            <TableCell className="font-medium">{c.caseNumber}</TableCell>
                            <TableCell>{localizedText(i18n.language, c.patientName, c.patientNameAr)}</TableCell>
                            <TableCell>{localizedText(i18n.language, c.dentistName, c.dentistNameAr)}</TableCell>
                            <TableCell>{localizedText(i18n.language, c.product, c.productNameAr)}</TableCell>
                            <TableCell>
                              {canChangeStatus && statusOptions.includes(c.status) ? (
                                <select
                                  value={c.status}
                                  disabled={statusUpdatingId === c.id}
                                  onChange={(e) => handleStatusChange(c, e.target.value as CaseStatus)}
                                  className="text-xs rounded border border-input bg-background px-2 py-1"
                                >
                                  {statusOptions.map((s) => (
                                    <option key={s} value={s}>
                                      {t(`cases.statuses.${s}`)}
                                    </option>
                                  ))}
                                </select>
                              ) : (
                                <span className="text-xs text-muted-foreground">
                                  {t(`cases.statuses.${c.status}`)}
                                </span>
                              )}
                              <Badge variant="outline" className={cn('gap-1 ms-2', statusConfig[c.status].color)}>
                                <StatusIcon className="w-3 h-3" />
                              </Badge>
                            </TableCell>
                            <TableCell>
                              <Badge variant="outline" className={priorityColors[c.priority]}>
                                {t(`cases.priorities.${c.priority}`)}
                              </Badge>
                            </TableCell>
                            <TableCell className="tabular-nums">{c.receivedDate ? date(c.receivedDate) : '—'}</TableCell>
                            <TableCell className="tabular-nums">{date(c.dueDate)}</TableCell>
                            <TableCell className="tabular-nums">{c.deliveredDate ? date(c.deliveredDate) : '—'}</TableCell>
                            <TableCell>
                              <div className="flex items-center gap-1">
                                <Button variant="ghost" size="icon" onClick={() => onViewCase(c)}>
                                  <Eye className="w-4 h-4" />
                                </Button>
                                {canDeleteCases && (
                                  <Button variant="ghost" size="icon" onClick={() => setDeleteTarget(c)}>
                                    <XCircle className="w-4 h-4" />
                                  </Button>
                                )}
                              </div>
                            </TableCell>
                          </TableRow>
                        );
                      })
                    )}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          </TabsContent>
        </Tabs>
      )}

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: deleteTarget?.caseNumber ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}