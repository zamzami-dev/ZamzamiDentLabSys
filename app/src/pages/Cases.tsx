import { useState, useEffect } from 'react';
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
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { getCases } from '@/services/caseService';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import type { Case, CaseStatus } from '@/types';
import {
  Plus,
  Search,
  Filter,
  Eye,
  Edit,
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

export default function Cases() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  
  const [cases, setCases] = useState<Case[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<CaseStatus | 'all'>('all');

  // جلب البيانات مرة واحدة عند تحميل المكوّن لمنع الـ Loop
  useEffect(() => {
    const fetchCasesData = async () => {
      try {
        setLoading(true);
        const data = await getCases();
        setCases(data);
      } catch (error) {
        console.error('Failed to fetch cases:', error);
      } finally {
        setLoading(false);
      }
    };

    fetchCasesData();
  }, []);
 console.log(cases);
  const filteredCases = cases.filter((c) => {
    const searchLower = search.toLowerCase();
    const matchesSearch =
      search === '' ||
      (c.caseNumber?.toLowerCase() || '').includes(searchLower) ||
      (c.patientName?.toLowerCase() || '').includes(searchLower) ||
      (c.dentistName?.toLowerCase() || '').includes(searchLower);
      
    const matchesStatus = statusFilter === 'all' || c.status === statusFilter;
    return matchesSearch && matchesStatus;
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

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('cases.title')}</h1>
        <Button>
          <Plus className="w-4 h-4 mr-2" />
          {t('cases.newCase')}
        </Button>
      </div>

      {/* Filters */}
      <Card>
        <CardContent className="p-4">
          <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
            <div className="relative flex-1 max-w-sm">
              <Search className={cn('absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground', isRTL ? 'right-3' : 'left-3')} />
              <Input
                placeholder={t('cases.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className={isRTL ? 'pr-10' : 'pl-10'}
              />
            </div>
            <Button variant="outline" size="icon">
              <Filter className="w-4 h-4" />
            </Button>
          </div>
        </CardContent>
      </Card>

      {/* Status Tabs & Table */}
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
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.caseNumber')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.patient')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.dentist')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.product')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.status')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.priority')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.dueDate')}</TableHead>
                    <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.actions')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {filteredCases.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={8} className="text-center py-8 text-muted-foreground">
                        {t('common.noData')}
                      </TableCell>
                    </TableRow>
                  ) : (
                    filteredCases.map((c) => {
                      const StatusIcon = statusConfig[c.status].icon;
                      return (
                        <TableRow key={c.id}>
                          <TableCell className="font-medium">{c.caseNumber}</TableCell>
                          <TableCell>{c.patientName}</TableCell>
                          <TableCell>{c.dentistName}</TableCell>
                          <TableCell>{c.product}</TableCell>
                          <TableCell>
                            <Badge variant="outline" className={cn('gap-1', statusConfig[c.status].color)}>
                              <StatusIcon className="w-3 h-3" />
                              {t(`cases.statuses.${c.status}`)}
                            </Badge>
                          </TableCell>
                          <TableCell>
                            <Badge variant="outline" className={priorityColors[c.priority]}>
                              {t(`cases.priorities.${c.priority}`)}
                            </Badge>
                          </TableCell>
                          <TableCell>{c.dueDate}</TableCell>
                          <TableCell>
                            <div className={cn('flex items-center gap-1', isRTL && 'flex-row-reverse')}>
                              <Dialog>
                                <DialogTrigger asChild>
                                  <Button
                                    variant="ghost"
                                    size="icon"
                                  >
                                    <Eye className="w-4 h-4" />
                                  </Button>
                                </DialogTrigger>
                                <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
                                  <DialogHeader>
                                    <DialogTitle>{t('cases.caseDetails')} - {c.caseNumber}</DialogTitle>
                                  </DialogHeader>
                                  <CaseDetails caseData={c} />
                                </DialogContent>
                              </Dialog>
                              <Button variant="ghost" size="icon">
                                <Edit className="w-4 h-4" />
                              </Button>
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
    </div>
  );
}

function CaseDetails({ caseData }: { caseData: Case }) {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  return (
    <div className="space-y-6">
      {/* Case Info */}
      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.patient')}</label>
          <p className="font-medium">{caseData.patientName}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.dentist')}</label>
          <p className="font-medium">{caseData.dentistName}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.clinic')}</label>
          <p className="font-medium">{caseData.clinicName}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.product')}</label>
          <p className="font-medium">{caseData.product}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.material')}</label>
          <p className="font-medium">{caseData.material}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.teeth')}</label>
          <p className="font-medium">{caseData.teeth}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.shade')}</label>
          <p className="font-medium">{caseData.shade}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.receivedDate')}</label>
          <p className="font-medium">{caseData.receivedDate}</p>
        </div>
      </div>

      {caseData.notes && (
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.notes')}</label>
          <p className="text-sm mt-1">{caseData.notes}</p>
        </div>
      )}

      {/* Steps Timeline */}
      <div>
        <h3 className="font-medium mb-3">{t('cases.steps')}</h3>
        <div className="space-y-3">
          {caseData.steps.map((step, index) => (
            <div
              key={step.id}
              className={cn(
                'flex items-center gap-3 p-3 rounded-lg border',
                step.status === 'completed' && 'bg-green-50 dark:bg-green-900/20 border-green-200 dark:border-green-800',
                step.status === 'in_progress' && 'bg-amber-50 dark:bg-amber-900/20 border-amber-200 dark:border-amber-800',
                step.status === 'pending' && 'bg-gray-50 dark:bg-gray-800/50 border-gray-200 dark:border-gray-700',
                isRTL && 'flex-row-reverse text-right'
              )}
            >
              <div className={cn(
                'w-8 h-8 rounded-full flex items-center justify-center flex-shrink-0 text-sm font-medium',
                step.status === 'completed' && 'bg-green-500 text-white',
                step.status === 'in_progress' && 'bg-amber-500 text-white',
                step.status === 'pending' && 'bg-gray-300 dark:bg-gray-600 text-gray-600 dark:text-gray-400',
              )}>
                {step.status === 'completed' ? (
                  <CheckCircle className="w-4 h-4" />
                ) : (
                  index + 1
                )}
              </div>
              <div className="flex-1">
                <p className="font-medium text-sm">{step.name}</p>
                {step.technician && (
                  <p className="text-xs text-muted-foreground">{step.technician}</p>
                )}
              </div>
              {step.startedAt && (
                <div className="text-xs text-muted-foreground">
                  {step.completedAt ? `${step.startedAt} → ${step.completedAt}` : step.startedAt}
                </div>
              )}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
