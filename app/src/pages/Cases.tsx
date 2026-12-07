import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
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
import { cn } from '@/lib/utils';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { casesService, clinicsService, dentistsService, patientsService, productsService, techniciansService, pricingService } from '@/api/services';
import { mapCase, mapCaseListItem, mapClinic, mapDentist, mapPatient, mapProduct, mapTechnician } from '@/api/mappers';
import { CASE_STATUS_NUM, PRIORITY_NUM } from '@/api/mappers';
import { hasPermission } from '@/auth/access';
import type { Case, CaseStatus, CaseStep, Clinic, Dentist, Patient, Product, Technician } from '@/types';
import type { CaseTypeDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';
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
  Save,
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

interface CaseItemForm {
  productID: string;
  toothNumbers: string;
  shadeNote: string;
  quantity: string;
  unitPrice: string;
}

const emptyItem = (products: Product[]): CaseItemForm => {
  const first = products[0];
  return {
    productID: first ? String(first.id) : '',
    toothNumbers: '',
    shadeNote: '',
    quantity: '1',
    unitPrice: first ? String(first.basePrice) : '0',
  };
};

export default function Cases() {
  const { t } = useTranslation();
  const { date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<CaseStatus | 'all'>('all');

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

  const { data: clinicsData } = useAsyncData<Clinic[]>(
    async () => (await clinicsService.list(labId)).map(mapClinic),
    [labId],
  );
  const { data: dentistsData } = useAsyncData<Dentist[]>(
    async () => (await dentistsService.list(labId)).map(mapDentist),
    [labId],
  );
  const { data: patientsData } = useAsyncData<Patient[]>(
    async () => (await patientsService.list(labId)).map(mapPatient),
    [labId],
  );
  const { data: productsData } = useAsyncData<Product[]>(
    async () => (await productsService.list(labId)).map(mapProduct),
    [labId],
  );
  const { data: techniciansData } = useAsyncData<Technician[]>(
    async () => (await techniciansService.list(labId)).map(mapTechnician),
    [labId],
  );
  const { data: caseTypesData } = useAsyncData<CaseTypeDto[]>(
    async () => pricingService.caseTypes(labId),
    [labId],
  );

  const cases = data ?? [];
  const clinics = clinicsData ?? [];
  const dentists = dentistsData ?? [];
  const patients = patientsData ?? [];
  const products = productsData ?? [];
  const technicians = techniciansData ?? [];
  const caseTypes = caseTypesData ?? [];
  const canUpdateCases = hasPermission(user, 'cases.update');

  const [dialogOpen, setDialogOpen] = useState(false);
  const [caseItems, setCaseItems] = useState<CaseItemForm[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Case | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [detailsCase, setDetailsCase] = useState<Case | null>(null);
  const [statusUpdatingId, setStatusUpdatingId] = useState<number | null>(null);

  // The dialog can open before products finish loading; fill the empty row then.
  useEffect(() => {
    if (!dialogOpen || products.length === 0) return;
    setCaseItems((prev) => prev.map((item) => {
      if (item.productID) return item;
      const first = products[0];
      return {
        ...item,
        productID: String(first.id),
        unitPrice: Number(item.unitPrice) > 0 ? item.unitPrice : String(first.basePrice),
      };
    }));
  }, [dialogOpen, products]);

  const filteredCases = cases.filter((c) => {
    const searchLower = search.toLowerCase();
    return (
      search === '' ||
      (c.caseNumber?.toLowerCase() || '').includes(searchLower) ||
      (c.patientName?.toLowerCase() || '').includes(searchLower) ||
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

  const clinicOptions = clinics.map((c) => ({ value: String(c.id), label: c.name }));
  const dentistOptions = dentists.map((d) => ({ value: String(d.id), label: d.name }));
  const patientOptions = patients.map((p) => ({ value: String(p.id), label: p.name }));
  const caseTypeOptions = caseTypes.map((c) => ({ value: String(c.caseTypeID), label: c.name }));

  const fields: FieldDef[] = [
    { name: 'clinicID', label: t('cases.clinic'), type: 'select', options: clinicOptions, required: true },
    { name: 'dentistID', label: t('cases.dentist'), type: 'select', options: dentistOptions, required: true },
    { name: 'patientID', label: t('cases.patient'), type: 'select', options: patientOptions },
    { name: 'caseTypeID', label: t('cases.caseType'), type: 'select', options: caseTypeOptions },
    { name: 'technicianWageCap', label: t('cases.wageCap'), type: 'number', min: 0, step: '0.01' },
    { name: 'dueDate', label: t('cases.dueDate'), type: 'date', required: true, dateAfterToday: true },
    {
      name: 'priority',
      label: t('cases.priority'),
      type: 'select',
      options: [
        { value: 'low', label: t('cases.priorities.low') },
        { value: 'normal', label: t('cases.priorities.normal') },
        { value: 'high', label: t('cases.priorities.high') },
        { value: 'urgent', label: t('cases.priorities.urgent') },
      ],
    },
    { name: 'clinicalNotes', label: t('cases.notes'), type: 'textarea', maxLength: 1000 },
  ];

  const initialValues = {
    clinicID: clinics[0] ? String(clinics[0].id) : '',
    dentistID: dentists[0] ? String(dentists[0].id) : '',
    patientID: '',
    caseTypeID: '',
    technicianWageCap: '',
    dueDate: new Date().toISOString().slice(0, 10),
    priority: 'normal',
    clinicalNotes: '',
  };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setFormError(null);

    const invalidItem = caseItems.find(
      (item) => !item.productID || !item.toothNumbers.trim() || Number(item.quantity) <= 0,
    );
    if (invalidItem) {
      setFormError(t('cases.itemsValidation'));
      return;
    }

    setSubmitting(true);
    try {
      const payload = {
        clinicID: Number(values.clinicID),
        dentistID: Number(values.dentistID),
        patientID: values.patientID ? Number(values.patientID) : null,
        dueDate: String(values.dueDate ?? ''),
        priority: PRIORITY_NUM[String(values.priority ?? 'normal') as Case['priority']],
        clinicalNotes: values.clinicalNotes ? String(values.clinicalNotes) : null,
        caseTypeID: values.caseTypeID ? Number(values.caseTypeID) : null,
        technicianWageCap:
          values.technicianWageCap === '' || values.technicianWageCap === null || values.technicianWageCap === undefined
            ? null
            : Number(values.technicianWageCap),
        items: caseItems.map((item) => ({
          productID: Number(item.productID),
          toothNumbers: item.toothNumbers.trim(),
          shadeNote: item.shadeNote.trim() || null,
          quantity: Number(item.quantity),
          unitPrice: Number(item.unitPrice),
        })),
      };
      await casesService.create(payload);
      setDialogOpen(false);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const updateItem = (index: number, patch: Partial<CaseItemForm>) => {
    setCaseItems((prev) => prev.map((item, i) => (i === index ? { ...item, ...patch } : item)));
  };

  const changeItemProduct = (index: number, productID: string) => {
    const product = products.find((p) => String(p.id) === productID);
    updateItem(index, {
      productID,
      unitPrice: product ? String(product.basePrice) : '0',
    });
  };

  const addItem = () => setCaseItems((prev) => [...prev, emptyItem(products)]);

  const removeItem = (index: number) =>
    setCaseItems((prev) => (prev.length === 1 ? prev : prev.filter((_, i) => i !== index)));

  const handleStatusChange = async (caseItem: Case, newStatus: CaseStatus) => {
    setStatusUpdatingId(caseItem.id);
    try {
      await casesService.updateStatus(caseItem.id, CASE_STATUS_NUM[newStatus]);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setStatusUpdatingId(null);
    }
  };

  const openDetails = async (caseItem: Case) => {
    try {
      const full = await casesService.getById(caseItem.id);
      setDetailsCase(mapCase(full));
    } catch (err) {
      setFormError(getErrorMessage(err));
    }
  };

  const refreshDetails = async (id: number) => {
    try {
      const full = await casesService.getById(id);
      setDetailsCase(mapCase(full));
    } catch (err) {
      setFormError(getErrorMessage(err));
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await casesService.delete(deleteTarget.id);
      setDeleteTarget(null);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('cases.title')}</h1>
        <Button onClick={() => { setFormError(null); setCaseItems([emptyItem(products)]); setDialogOpen(true); }}>
          <Plus className="w-4 h-4 me-2" />
          {t('cases.newCase')}
        </Button>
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

      {formError && (
        <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
          {formError}
        </div>
      )}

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
                      <TableHead className="text-start">{t('cases.dueDate')}</TableHead>
                      <TableHead className="text-start">{t('cases.actions')}</TableHead>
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
                              <select
                                value={c.status}
                                disabled={statusUpdatingId === c.id}
                                onChange={(e) => handleStatusChange(c, e.target.value as CaseStatus)}
                                className="text-xs rounded border border-input bg-background px-2 py-1"
                              >
                                {Object.keys(statusConfig).map((s) => (
                                  <option key={s} value={s}>
                                    {t(`cases.statuses.${s}`)}
                                  </option>
                                ))}
                              </select>
                              <Badge variant="outline" className={cn('gap-1 ms-2', statusConfig[c.status].color)}>
                                <StatusIcon className="w-3 h-3" />
                              </Badge>
                            </TableCell>
                            <TableCell>
                              <Badge variant="outline" className={priorityColors[c.priority]}>
                                {t(`cases.priorities.${c.priority}`)}
                              </Badge>
                            </TableCell>
                            <TableCell className="tabular-nums">{date(c.dueDate)}</TableCell>
                            <TableCell>
                              <div className="flex items-center gap-1">
                                <Dialog>
                                  <DialogTrigger asChild>
                                    <Button variant="ghost" size="icon" onClick={() => openDetails(c)}>
                                      <Eye className="w-4 h-4" />
                                    </Button>
                                  </DialogTrigger>
                                  <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
                                    <DialogHeader>
                                      <DialogTitle>{t('cases.caseDetails')} - {c.caseNumber}</DialogTitle>
                                    </DialogHeader>
                                    {detailsCase && detailsCase.id === c.id && (
                                      <CaseDetails
                                        caseData={detailsCase}
                                        technicians={technicians}
                                        canUpdate={canUpdateCases}
                                        onUpdated={() => {
                                          // Step changes can auto-update the case status, so refresh both
                                          // the open details and the list row behind the dialog.
                                          refreshDetails(detailsCase.id);
                                          reload();
                                        }}
                                      />
                                    )}
                                  </DialogContent>
                                </Dialog>
                                <Button variant="ghost" size="icon" onClick={() => setDeleteTarget(c)}>
                                  <XCircle className="w-4 h-4" />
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
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={t('cases.newCase')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      >
        <div className="space-y-3 border-t border-border pt-4">
          <div className="flex items-center justify-between">
            <Label className="text-sm font-medium">{t('cases.items')}</Label>
            <Button type="button" variant="outline" size="sm" onClick={addItem} disabled={submitting}>
              <Plus className="w-4 h-4 me-1" />
              {t('cases.addItem')}
            </Button>
          </div>

          {caseItems.map((item, index) => (
            <div key={index} className="grid grid-cols-2 gap-2 rounded-md border border-border p-3 md:grid-cols-6">
              <div className="col-span-2 space-y-1">
                <Label htmlFor={`item-product-${index}`} className="text-xs">{t('cases.product')}</Label>
                <select
                  id={`item-product-${index}`}
                  value={item.productID}
                  onChange={(e) => changeItemProduct(index, e.target.value)}
                  disabled={submitting}
                  className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
                >
                  <option value="">{t('common.select')}</option>
                  {products.map((product) => (
                    <option key={product.id} value={String(product.id)}>
                      {product.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1">
                <Label htmlFor={`item-teeth-${index}`} className="text-xs">{t('cases.teeth')}</Label>
                <Input
                  id={`item-teeth-${index}`}
                  value={item.toothNumbers}
                  onChange={(e) => updateItem(index, { toothNumbers: e.target.value })}
                  disabled={submitting}
                  maxLength={100}
                />
              </div>
              <div className="space-y-1">
                <Label htmlFor={`item-qty-${index}`} className="text-xs">{t('common.quantity')}</Label>
                <Input
                  id={`item-qty-${index}`}
                  type="number"
                  min={1}
                  max={255}
                  value={item.quantity}
                  onChange={(e) => updateItem(index, { quantity: e.target.value })}
                  disabled={submitting}
                />
              </div>
              <div className="space-y-1">
                <Label htmlFor={`item-price-${index}`} className="text-xs">{t('materials.unitPrice')}</Label>
                <Input
                  id={`item-price-${index}`}
                  type="number"
                  min={0}
                  step="0.01"
                  value={item.unitPrice}
                  onChange={(e) => updateItem(index, { unitPrice: e.target.value })}
                  disabled={submitting}
                />
              </div>
              <div className="space-y-1">
                <Label htmlFor={`item-shade-${index}`} className="text-xs">{t('cases.shade')}</Label>
                <Input
                  id={`item-shade-${index}`}
                  value={item.shadeNote}
                  onChange={(e) => updateItem(index, { shadeNote: e.target.value })}
                  disabled={submitting}
                  maxLength={100}
                />
              </div>
              <div className="col-span-2 flex justify-end md:col-span-6">
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  className="text-destructive"
                  onClick={() => removeItem(index)}
                  disabled={submitting || caseItems.length === 1}
                >
                  <XCircle className="w-4 h-4 me-1" />
                  {t('common.delete')}
                </Button>
              </div>
            </div>
          ))}
        </div>
      </EntityFormDialog>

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

function CaseDetails({
  caseData,
  technicians,
  canUpdate,
  onUpdated,
}: {
  caseData: Case;
  technicians: Technician[];
  canUpdate: boolean;
  onUpdated: () => void;
}) {
  const { t } = useTranslation();
  const { date } = useFormat();

  // Group steps by case item so each product's workflow is shown separately.
  const stepGroups = caseData.steps.reduce<{ key: string; label: string; steps: CaseStep[] }[]>(
    (groups, step) => {
      const key = step.itemID ? `item-${step.itemID}` : 'general';
      let group = groups.find((g) => g.key === key);
      if (!group) {
        group = { key, label: step.productName ?? '', steps: [] };
        groups.push(group);
      }
      if (!group.label && step.productName) group.label = step.productName;
      group.steps.push(step);
      return groups;
    },
    [],
  );

  return (
    <div className="space-y-6">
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
          <p className="font-medium">{caseData.material || '—'}</p>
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
          <p className="font-medium tabular-nums">{date(caseData.receivedDate)}</p>
        </div>
      </div>

      {caseData.notes && (
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.notes')}</label>
          <p className="text-sm mt-1">{caseData.notes}</p>
        </div>
      )}

      <div>
        <h3 className="font-medium mb-3">{t('cases.steps')}</h3>
        <div className="space-y-5">
          {stepGroups.map((group) => (
            <div key={group.key} className="space-y-3">
              {group.label && (
                <h4 className="text-sm font-semibold text-muted-foreground border-b border-border pb-1">
                  {group.label}
                </h4>
              )}
              {group.steps.map((step, index) => (
                <StepRow
                  key={`${step.id}-${step.status}-${String(step.qcPassed)}`}
                  caseId={caseData.id}
                  step={step}
                  index={index}
                  technicians={technicians}
                  canUpdate={canUpdate}
                  onUpdated={onUpdated}
                />
              ))}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}

const STEP_STATUS_NUM: Record<string, number> = {
  pending: 1,
  in_progress: 2,
  completed: 3,
  skipped: 4,
};

function StepRow({
  caseId,
  step,
  index,
  technicians,
  canUpdate,
  onUpdated,
}: {
  caseId: number;
  step: CaseStep;
  index: number;
  technicians: Technician[];
  canUpdate: boolean;
  onUpdated: () => void;
}) {
  const { t } = useTranslation();
  const { date } = useFormat();
  const [status, setStatus] = useState<'pending' | 'in_progress' | 'completed' | 'skipped'>(
    step.status === 'completed' ? 'completed' : step.status,
  );
  const [technicianId, setTechnicianId] = useState(
    technicians.find((technician) => technician.name === step.technician)?.id
      ? String(technicians.find((technician) => technician.name === step.technician)?.id)
      : '',
  );
  const [qc, setQc] = useState(step.qcPassed === true ? 'pass' : step.qcPassed === false ? 'fail' : '');
  const [remarks, setRemarks] = useState(step.remarks ?? '');
  const [isRework, setIsRework] = useState(false);
  const [faultSide, setFaultSide] = useState('');
  const [reworkFactor, setReworkFactor] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const save = async () => {
    setSaving(true);
    setError(null);
    try {
      await casesService.updateStep(caseId, step.id, {
        status: STEP_STATUS_NUM[status] ?? 1,
        technicianID: technicianId ? Number(technicianId) : null,
        remarks: remarks.trim() || null,
        qcPassed: step.isQcStage ? (qc === '' ? null : qc === 'pass') : null,
        isRework,
        faultSide: isRework && faultSide ? Number(faultSide) : null,
        reworkFactor:
          isRework && reworkFactor !== '' && reworkFactor !== null
            ? Number(reworkFactor)
            : null,
      });
      onUpdated();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div
      className={cn(
        'rounded-lg border p-3 space-y-2',
        step.status === 'completed' && 'bg-green-50 dark:bg-green-900/20 border-green-200 dark:border-green-800',
        step.status === 'in_progress' && 'bg-amber-50 dark:bg-amber-900/20 border-amber-200 dark:border-amber-800',
        step.status === 'pending' && 'bg-gray-50 dark:bg-gray-800/50 border-gray-200 dark:border-gray-700',
      )}
    >
      <div className="flex items-center gap-3">
        <div
          className={cn(
            'w-8 h-8 rounded-full flex items-center justify-center flex-shrink-0 text-sm font-medium',
            step.status === 'completed' && 'bg-green-500 text-white',
            step.status === 'in_progress' && 'bg-amber-500 text-white',
            step.status === 'pending' && 'bg-gray-300 dark:bg-gray-600 text-gray-600 dark:text-gray-400',
          )}
        >
          {step.status === 'completed' ? <CheckCircle className="w-4 h-4" /> : index + 1}
        </div>
        <div className="flex-1">
          <p className="font-medium text-sm">{step.name}</p>
          {step.technician && <p className="text-xs text-muted-foreground">{step.technician}</p>}
        </div>
        {step.startedAt && (
          <div className="text-xs text-muted-foreground">
            {step.completedAt ? `${date(step.startedAt)} → ${date(step.completedAt)}` : date(step.startedAt)}
          </div>
        )}
      </div>

      {canUpdate && (
        <>
        <div className="grid grid-cols-1 md:grid-cols-4 gap-2">
          <select
            className="h-8 rounded-md border border-input bg-background px-2 text-xs"
            value={status}
            onChange={(event) => setStatus(event.target.value as typeof status)}
          >
            <option value="pending">{t('cases.stepStatuses.pending')}</option>
            <option value="in_progress">{t('cases.stepStatuses.in_progress')}</option>
            <option value="completed">{t('cases.stepStatuses.completed')}</option>
            <option value="skipped">{t('cases.stepStatuses.skipped')}</option>
          </select>
          <select
            className="h-8 rounded-md border border-input bg-background px-2 text-xs"
            value={technicianId}
            onChange={(event) => setTechnicianId(event.target.value)}
          >
            <option value="">{t('cases.technician')}</option>
            {technicians.map((technician) => (
              <option key={technician.id} value={technician.id}>
                {technician.name}
              </option>
            ))}
          </select>
          {step.isQcStage ? (
            <select
              className="h-8 rounded-md border border-input bg-background px-2 text-xs"
              value={qc}
              onChange={(event) => setQc(event.target.value)}
            >
              <option value="">{t('cases.qcResult')}</option>
              <option value="pass">{t('cases.qcPass')}</option>
              <option value="fail">{t('cases.qcFail')}</option>
            </select>
          ) : (
            <Input
              className="h-8 text-xs"
              value={remarks}
              onChange={(event) => setRemarks(event.target.value)}
              placeholder={t('cases.remarks')}
            />
          )}
          <Button size="sm" variant="outline" onClick={() => void save()} disabled={saving}>
            <Save className="w-3 h-3 me-1" />
            {saving ? t('common.saving') : t('common.save')}
          </Button>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <label className="flex items-center gap-2 text-xs">
            <input
              type="checkbox"
              checked={isRework}
              onChange={(event) => setIsRework(event.target.checked)}
              className="h-4 w-4 accent-primary"
            />
            {t('cases.rework')}
          </label>
          {isRework && (
            <>
              <select
                className="h-8 rounded-md border border-input bg-background px-2 text-xs"
                value={faultSide}
                onChange={(event) => setFaultSide(event.target.value)}
              >
                <option value="">{t('cases.faultSide')}</option>
                <option value="1">{t('cases.faultSides.lab')}</option>
                <option value="2">{t('cases.faultSides.clinic')}</option>
                <option value="3">{t('cases.faultSides.patient')}</option>
                <option value="4">{t('cases.faultSides.unknown')}</option>
              </select>
              <Input
                type="number"
                className="h-8 w-28 text-xs"
                min={0}
                max={1}
                step="0.01"
                value={reworkFactor}
                onChange={(event) => setReworkFactor(event.target.value)}
                placeholder={t('cases.reworkFactor')}
              />
            </>
          )}
        </div>
        </>
      )}

      {step.isQcStage && canUpdate && (
        <Input
          className="h-8 text-xs"
          value={remarks}
          onChange={(event) => setRemarks(event.target.value)}
          placeholder={t('cases.remarks')}
        />
      )}

      {error && <p className="text-xs text-destructive">{error}</p>}
    </div>
  );
}
