import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Progress } from '@/components/ui/progress';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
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
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { cn } from '@/lib/utils';
import { Plus, Search, Wrench, Phone, Mail, Briefcase, FileText, RefreshCw } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { techniciansService } from '@/api/services';
import { mapTechnician, localizedText } from '@/api/mappers';
import type { Technician } from '@/types';
import type { TechnicianBalanceDto, TechnicianStatementDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { DocumentActions } from '@/features/printing/DocumentActions';
import { buildTechnicianStatementPrintModel } from '@/features/printing/documentModels';
import { getErrorMessage } from '@/api/client';

const STATUS_BADGE: Record<string, string> = {
  Pending: 'bg-amber-100 text-amber-700 border-amber-200',
  Accrued: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Reversed: 'bg-red-100 text-red-700 border-red-200',
};

export default function Technicians() {
  const { t, i18n } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Technician[]>(
    async () => (await techniciansService.list(labId)).map(mapTechnician),
    [labId],
  );

  const {
    data: balancesData,
    loading: balancesLoading,
    error: balancesError,
    reload: reloadBalances,
  } = useAsyncData<TechnicianBalanceDto[]>(
    async () => techniciansService.balances(labId),
    [labId],
  );

  const technicians = data ?? [];
  const balances = balancesData ?? [];

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Technician | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Technician | null>(null);
  const [deleting, setDeleting] = useState(false);

  const [statementTech, setStatementTech] = useState<TechnicianBalanceDto | null>(null);
  const [statement, setStatement] = useState<TechnicianStatementDto | null>(null);
  const [statementLoading, setStatementLoading] = useState(false);
  const [statementError, setStatementError] = useState<string | null>(null);
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');

  const filtered = technicians.filter(
    (tech) =>
      search === '' ||
      tech.name.toLowerCase().includes(search.toLowerCase()) ||
      (tech.nameAr ?? '').toLowerCase().includes(search.toLowerCase()) ||
      tech.specialty.toLowerCase().includes(search.toLowerCase()),
  );

  const filteredBalances = balances.filter(
    (b) =>
      search === '' ||
      b.technicianName.toLowerCase().includes(search.toLowerCase()) ||
      (b.specialization ?? '').toLowerCase().includes(search.toLowerCase()),
  );

  const statementDocument = useMemo(
    () => (statement ? buildTechnicianStatementPrintModel(statement, i18n.language || 'ar') : null),
    [statement, i18n.language],
  );

  const fields: FieldDef[] = [
    { name: 'firstName', label: t('common.firstName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'lastName', label: t('common.lastName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'firstNameAr', label: t('common.firstNameAr'), type: 'text', maxLength: 100 },
    { name: 'lastNameAr', label: t('common.lastNameAr'), type: 'text', maxLength: 100 },
    { name: 'specialization', label: t('technicians.specialty'), type: 'text', maxLength: 100 },
    { name: 'hourlyRate', label: t('common.hourlyRate'), type: 'number', min: 0 },
    { name: 'monthlySalary', label: t('common.monthlySalary'), type: 'number', min: 0, step: '0.01' },
    { name: 'dailyCapacity', label: t('technicians.dailyCapacity'), type: 'number', min: 1, max: 100, step: '1' },
    { name: 'phone', label: t('technicians.phone'), type: 'text', phone: true },
    { name: 'email', label: t('technicians.email'), type: 'text', email: true },
    { name: 'hiredAt', label: t('common.hiredAt'), type: 'date', dateNotFuture: true },
    { name: 'isActive', label: t('technicians.status'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (tech: Technician) => { setEditing(tech); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        firstName: editing.name.split(' ')[0] ?? '',
        lastName: editing.name.split(' ').slice(1).join(' '),
        firstNameAr: (editing.nameAr ?? '').split(' ')[0] ?? '',
        lastNameAr: (editing.nameAr ?? '').split(' ').slice(1).join(' '),
        specialization: editing.specialty,
        hourlyRate: editing.hourlyRate,
        monthlySalary: editing.monthlySalary,
        dailyCapacity: editing.dailyCapacity,
        phone: editing.phone,
        email: editing.email,
        hiredAt: editing.hiredAt,
        isActive: editing.status === 'active',
      }
    : {
        firstName: '',
        lastName: '',
        firstNameAr: '',
        lastNameAr: '',
        specialization: '',
        hourlyRate: 0,
        monthlySalary: 0,
        dailyCapacity: 8,
        phone: '',
        email: '',
        hiredAt: '',
        isActive: true,
      };

  const reloadAll = async () => {
    await Promise.all([reload(), reloadBalances()]);
  };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        firstName: String(values.firstName ?? ''),
        lastName: String(values.lastName ?? ''),
        firstNameAr: values.firstNameAr ? String(values.firstNameAr) : null,
        lastNameAr: values.lastNameAr ? String(values.lastNameAr) : null,
        specialization: values.specialization ? String(values.specialization) : null,
        hourlyRate: Number(values.hourlyRate ?? 0),
        monthlySalary: Number(values.monthlySalary ?? 0),
        dailyCapacity: Number(values.dailyCapacity ?? 8),
        phone: values.phone ? String(values.phone) : null,
        email: values.email ? String(values.email) : null,
        hiredAt: values.hiredAt ? String(values.hiredAt) : null,
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await techniciansService.update(editing.id, payload);
      } else {
        await techniciansService.create(payload);
      }
      setDialogOpen(false);
      await reloadAll();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await techniciansService.delete(deleteTarget.id);
      setDeleteTarget(null);
      await reloadAll();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setDeleting(false);
    }
  };

  const loadStatement = async (tech: TechnicianBalanceDto, from = fromDate, to = toDate) => {
    setStatementLoading(true);
    setStatementError(null);
    try {
      const result = await techniciansService.statement(tech.technicianID, labId, from, to);
      setStatement(result);
    } catch (err) {
      setStatementError(getErrorMessage(err));
    } finally {
      setStatementLoading(false);
    }
  };

  const openStatement = (tech: TechnicianBalanceDto) => {
    setStatementTech(tech);
    setStatement(null);
    setStatementError(null);
    void loadStatement(tech);
  };

  const closeStatement = () => {
    setStatementTech(null);
    setStatement(null);
    setStatementError(null);
  };

  const wageTypeLabel = (value: string) =>
    value === 'Percentage'
      ? t('technicians.wageTypes.percentage')
      : t('technicians.wageTypes.fixed');

  const accrualLabel = (value: string) =>
    t(`technicians.accrualStatuses.${value.toLowerCase()}`, value);

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('technicians.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 me-2" />
          {t('technicians.newTechnician')}
        </Button>
      </div>

      <Tabs defaultValue="list">
        <TabsList>
          <TabsTrigger value="list">{t('technicians.tabs.list')}</TabsTrigger>
          <TabsTrigger value="balances">{t('technicians.tabs.balances')}</TabsTrigger>
        </TabsList>

        <Card>
          <CardContent className="p-4">
            <div className="flex items-center gap-4">
              <div className="relative flex-1 max-w-sm">
                <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  placeholder={t('common.search')}
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="ps-10"
                />
              </div>
            </div>
          </CardContent>
        </Card>

        <TabsContent value="list" className="space-y-4">
          {loading && <LoadingState />}
          {error && <ErrorState message={error} onRetry={reload} />}
          {!loading && !error && filtered.length === 0 && <EmptyState />}

          {!loading && !error && filtered.length > 0 && (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
              {filtered.map((tech) => (
                <Card key={tech.id} className={cn('hover:shadow-md transition-shadow', tech.status === 'inactive' && 'opacity-60')}>
                  <CardContent className="p-5">
                    <div className="flex items-start justify-between">
                      <div className="flex items-center gap-3">
                        <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
                          <Wrench className="w-6 h-6 text-primary" />
                        </div>
                        <div className="text-start">
                          <h3 className="font-semibold">{localizedText(i18n.language, tech.name, tech.nameAr)}</h3>
                          <Badge variant="outline" className="text-xs">{tech.specialty}</Badge>
                        </div>
                      </div>
                      <Badge variant={tech.status === 'active' ? 'default' : 'secondary'}>
                        {t(`technicians.${tech.status}`)}
                      </Badge>
                    </div>
                    <div className="mt-4 space-y-2">
                      <div className="flex items-center gap-2 text-sm text-muted-foreground">
                        <Phone className="w-4 h-4" />
                        <span>{tech.phone}</span>
                      </div>
                      <div className="flex items-center gap-2 text-sm text-muted-foreground">
                        <Mail className="w-4 h-4" />
                        <span>{tech.email}</span>
                      </div>
                    </div>
                    {tech.status === 'active' && (
                      <div className="mt-4 pt-3 border-t border-border">
                        <div className="flex items-center justify-between mb-2">
                          <span className="text-sm text-muted-foreground flex items-center gap-1">
                            <Briefcase className="w-3 h-3" /> {t('cases.title')}
                          </span>
                          <span className="font-semibold">{tech.activeCases} / {tech.dailyCapacity}</span>
                        </div>
                        <Progress value={Math.min(100, (tech.activeCases / Math.max(1, tech.dailyCapacity)) * 100)} className="h-2" />
                      </div>
                    )}
                    <div className="flex items-center gap-2 mt-3">
                      <Button variant="outline" size="sm" onClick={() => openEdit(tech)}>
                        {t('common.edit')}
                      </Button>
                      <Button variant="destructive" size="sm" onClick={() => setDeleteTarget(tech)}>
                        {t('common.delete')}
                      </Button>
                    </div>
                  </CardContent>
                </Card>
              ))}
            </div>
          )}
        </TabsContent>

        <TabsContent value="balances" className="space-y-4">
          <Card>
            <CardContent className="p-4 flex items-start gap-2 text-sm text-muted-foreground">
              <RefreshCw className="w-4 h-4 mt-0.5 shrink-0" />
              <span>{t('technicians.balanceHint')}</span>
            </CardContent>
          </Card>

          {balancesLoading && <LoadingState />}
          {balancesError && <ErrorState message={balancesError} onRetry={reloadBalances} />}
          {!balancesLoading && !balancesError && filteredBalances.length === 0 && <EmptyState />}

          {!balancesLoading && !balancesError && filteredBalances.length > 0 && (
            <Card>
              <CardContent className="overflow-x-auto p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('technicians.columns.technician')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.percentage')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.fixed')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.pending')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.accrued')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.total')}</TableHead>
                      <TableHead className="text-end">{t('technicians.columns.stages')}</TableHead>
                      <TableHead>{t('technicians.columns.lastAccrued')}</TableHead>
                      <TableHead />
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {filteredBalances.map((b) => (
                      <TableRow key={b.technicianID}>
                        <TableCell>
                          <div className="font-medium">{b.technicianName}</div>
                          <div className="text-xs text-muted-foreground">{b.specialization || '—'}</div>
                        </TableCell>
                        <TableCell className="text-end tabular-nums">{money(b.percentageAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(b.fixedAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums text-amber-700">{money(b.pendingAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums text-emerald-700">{money(b.accruedAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums font-semibold">{money(b.totalAmount)}</TableCell>
                        <TableCell className="text-end tabular-nums">{b.stageCount}</TableCell>
                        <TableCell className="tabular-nums">{b.lastAccruedAt ? date(b.lastAccruedAt) : '—'}</TableCell>
                        <TableCell className="text-end">
                          <Button variant="outline" size="sm" onClick={() => openStatement(b)}>
                            <FileText className="w-4 h-4 me-1.5" />
                            {t('technicians.statement.open')}
                          </Button>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>
      </Tabs>

      <Dialog open={Boolean(statementTech)} onOpenChange={(open) => !open && closeStatement()}>
        <DialogContent className="sm:max-w-5xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>
              {t('technicians.statement.title')} — {statementTech?.technicianName ?? ''}
            </DialogTitle>
            <DialogDescription>
              {statementTech?.specialization || t('technicians.statement.allPeriods')}
            </DialogDescription>
          </DialogHeader>

          <div className="flex flex-wrap items-end gap-2">
            <div className="space-y-1">
              <label className="text-xs text-muted-foreground" htmlFor="statement-from">
                {t('technicians.statement.from')}
              </label>
              <Input
                id="statement-from"
                type="date"
                value={fromDate}
                onChange={(e) => setFromDate(e.target.value)}
                className="w-40"
              />
            </div>
            <div className="space-y-1">
              <label className="text-xs text-muted-foreground" htmlFor="statement-to">
                {t('technicians.statement.to')}
              </label>
              <Input
                id="statement-to"
                type="date"
                value={toDate}
                onChange={(e) => setToDate(e.target.value)}
                className="w-40"
              />
            </div>
            <Button
              variant="secondary"
              disabled={statementLoading || !statementTech}
              onClick={() => statementTech && void loadStatement(statementTech)}
            >
              {t('technicians.statement.apply')}
            </Button>
          </div>

          {statementLoading && <LoadingState />}
          {statementError && <ErrorState message={statementError} onRetry={() => statementTech && void loadStatement(statementTech)} />}

          {!statementLoading && !statementError && statement && (
            <>
              <div className="grid grid-cols-2 md:grid-cols-5 gap-3">
                {[
                  { label: t('technicians.columns.percentage'), value: statement.percentageAmount },
                  { label: t('technicians.columns.fixed'), value: statement.fixedAmount },
                  { label: t('technicians.columns.pending'), value: statement.pendingAmount },
                  { label: t('technicians.columns.accrued'), value: statement.accruedAmount },
                  { label: t('technicians.columns.total'), value: statement.totalAmount },
                ].map((item) => (
                  <Card key={item.label}>
                    <CardContent className="p-3">
                      <div className="text-xs text-muted-foreground">{item.label}</div>
                      <div className="mt-1 font-semibold tabular-nums">{money(item.value)}</div>
                    </CardContent>
                  </Card>
                ))}
              </div>

              <div className="flex items-center justify-between gap-2">
                <span className="text-sm text-muted-foreground">
                  {t('technicians.statement.lineCount', { count: statement.lineCount })}
                </span>
                {statementDocument && <DocumentActions document={statementDocument} showLabels />}
              </div>

              <div className="overflow-x-auto rounded-md border">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('technicians.statement.date')}</TableHead>
                      <TableHead>{t('technicians.statement.case')}</TableHead>
                      <TableHead>{t('technicians.statement.clinic')}</TableHead>
                      <TableHead>{t('technicians.statement.stage')}</TableHead>
                      <TableHead>{t('technicians.statement.product')}</TableHead>
                      <TableHead>{t('technicians.statement.wageType')}</TableHead>
                      <TableHead>{t('technicians.statement.status')}</TableHead>
                      <TableHead className="text-end">{t('technicians.statement.amount')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {statement.lines.length === 0 ? (
                      <TableRow>
                        <TableCell colSpan={8} className="p-4 text-muted-foreground">
                          {t('technicians.statement.noLines')}
                        </TableCell>
                      </TableRow>
                    ) : statement.lines.map((line) => (
                      <TableRow key={line.stageLogID}>
                        <TableCell className="tabular-nums whitespace-nowrap">{date(line.createdAt)}</TableCell>
                        <TableCell className="font-mono whitespace-nowrap">{line.caseNumber || '—'}</TableCell>
                        <TableCell className="whitespace-nowrap">{line.clinicName || '—'}</TableCell>
                        <TableCell className="whitespace-nowrap">{line.stageName || '—'}</TableCell>
                        <TableCell className="whitespace-nowrap">{line.productName || '—'}</TableCell>
                        <TableCell className="whitespace-nowrap">{wageTypeLabel(line.wageType)}</TableCell>
                        <TableCell className="whitespace-nowrap">
                          <Badge variant="outline" className={STATUS_BADGE[line.accrualStatus]}>
                            {accrualLabel(line.accrualStatus)}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-end tabular-nums font-medium whitespace-nowrap">
                          {money(line.finalAmount)}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            </>
          )}
        </DialogContent>
      </Dialog>

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('technicians.editTechnician') : t('technicians.newTechnician')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: deleteTarget?.name ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}
