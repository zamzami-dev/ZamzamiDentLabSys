import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Badge } from '@/components/ui/badge';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { ToothPicker, ToothNumbersDisplay, ToothStatusChart } from '@/components/common/ToothPicker';
import { parseTeeth, type ToothState } from '@/lib/teeth';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { hasPermission } from '@/auth/access';
import { getErrorMessage } from '@/api/client';
import {
  caseRequestsService,
  clinicsService,
  dentistsService,
  lookupsService,
  patientsService,
  productsService,
} from '@/api/services';
import { PRIORITY_NUM } from '@/api/mappers';
import type {
  CaseRequestAttachmentDto,
  CaseRequestDto,
  CaseRequestItemDto,
  CaseRequestListDto,
  CaseRequestPayload,
  ClinicDto,
  DentistDto,
  PatientDto,
  ProductDto,
  ShadeDto,
} from '@/api/types';
import {
  Ban,
  CheckCircle2,
  Eye,
  FileText,
  Paperclip,
  Pencil,
  Plus,
  Search,
  Trash2,
  XCircle,
} from 'lucide-react';

const API_ORIGIN = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5001/api').replace(/\/api\/?$/, '');

const REQUEST_STATUS_NUM: Record<string, number> = {
  submitted: 1,
  accepted: 2,
  rejected: 3,
  cancelled: 4,
};

const STATUS_STYLES: Record<string, string> = {
  Submitted: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  Accepted: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
  Rejected: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  Cancelled: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-400',
};

const PRIORITY_STYLES: Record<string, string> = {
  Low: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-400',
  Normal: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  High: 'bg-orange-100 text-orange-700 dark:bg-orange-900/30 dark:text-orange-400',
  Urgent: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
};

interface RequestItemForm {
  productID: string;
  toothNumbers: string;
  shadeID: string;
  shadeNote: string;
  quantity: number;
  unitPrice: number | '';
  notes: string;
}

interface RequestFormState {
  clinicID: string;
  dentistID: string;
  patientID: string;
  patientNameFree: string;
  dueDate: string;
  priority: string;
  impressionType: string;
  clinicalNotes: string;
  specialInstructions: string;
  items: RequestItemForm[];
}

function toDateInput(date: Date): string {
  const copy = new Date(date);
  copy.setMinutes(copy.getMinutes() - copy.getTimezoneOffset());
  return copy.toISOString().slice(0, 10);
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function attachmentHref(url: string): string {
  return url.startsWith('http') ? url : `${API_ORIGIN}${url}`;
}

function emptyItem(products: ProductDto[]): RequestItemForm {
  const first = products[0];
  return {
    productID: first ? String(first.productID) : '',
    toothNumbers: '',
    shadeID: '',
    shadeNote: '',
    quantity: 1,
    unitPrice: first?.basePrice ?? '',
    notes: '',
  };
}

export default function Requests() {
  const { t } = useTranslation();
  const { date, dateTime, money, number } = useFormat();
  const { user } = useAuth();

  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [search, setSearch] = useState('');

  const { data, loading, error, reload } = useAsyncData<CaseRequestListDto[]>(
    async () => {
      const result = await caseRequestsService.list({
        status: statusFilter === 'all' ? undefined : REQUEST_STATUS_NUM[statusFilter],
        pageSize: 100,
      });
      return result.items;
    },
    [statusFilter],
  );

  const { data: clinicsData } = useAsyncData<ClinicDto[]>(
    async () => clinicsService.list(user?.labID ?? 1),
    [user?.labID],
  );
  const { data: dentistsData } = useAsyncData<DentistDto[]>(
    async () => dentistsService.list(user?.labID ?? 1),
    [user?.labID],
  );
  const { data: patientsData } = useAsyncData<PatientDto[]>(
    async () => patientsService.list(user?.labID ?? 1),
    [user?.labID],
  );
  const { data: productsData } = useAsyncData<ProductDto[]>(
    async () => productsService.list(user?.labID ?? 1),
    [user?.labID],
  );
  const { data: shadesData } = useAsyncData<ShadeDto[]>(async () => lookupsService.shades(), []);

  const clinics = clinicsData ?? [];
  const dentists = dentistsData ?? [];
  const patients = patientsData ?? [];
  const products = productsData ?? [];
  const shades = shadesData ?? [];

  const requests = data ?? [];
  const filtered = requests.filter((request) => {
    if (!search.trim()) return true;
    const term = search.trim().toLowerCase();
    return [
      request.requestNumber,
      request.patientName,
      request.dentistName,
      request.clinicName,
      request.productName,
    ].some((value) => (value ?? '').toLowerCase().includes(term));
  });

  const canCreate = hasPermission(user, 'requests.create');
  const canUpdate = hasPermission(user, 'requests.update');
  const canReview = hasPermission(user, 'requests.review');

  const linkedDentistId = user?.linkedEntityType === 'Dentist' ? user.linkedEntityID ?? null : null;
  const linkedClinicId = user?.linkedEntityType === 'Clinic' ? user.linkedEntityID ?? null : null;

  const [formOpen, setFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState<RequestFormState | null>(null);
  const [files, setFiles] = useState<File[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const [detailsOpen, setDetailsOpen] = useState(false);
  const [detailsLoading, setDetailsLoading] = useState(false);
  const [details, setDetails] = useState<CaseRequestDto | null>(null);

  const [rejectTarget, setRejectTarget] = useState<CaseRequestDto | null>(null);
  const [rejectReason, setRejectReason] = useState('');
  const [rejecting, setRejecting] = useState(false);

  const [acceptTarget, setAcceptTarget] = useState<CaseRequestDto | null>(null);
  const [accepting, setAccepting] = useState(false);

  const [cancelTarget, setCancelTarget] = useState<CaseRequestDto | null>(null);
  const [cancelling, setCancelling] = useState(false);

  const [attachmentTarget, setAttachmentTarget] = useState<number | null>(null);
  const [deletingAttachment, setDeletingAttachment] = useState(false);

  const [actionError, setActionError] = useState<string | null>(null);

  useEffect(() => {
    if (!detailsOpen) setActionError(null);
  }, [detailsOpen]);

  const buildEmptyForm = (): RequestFormState => {
    const dentistId = linkedDentistId
      ? String(linkedDentistId)
      : dentists[0]
        ? String(dentists[0].dentistID)
        : '';
    const selectedDentist = dentists.find((d) => String(d.dentistID) === dentistId);
    const clinicId = linkedClinicId
      ? String(linkedClinicId)
      : selectedDentist?.clinicID
        ? String(selectedDentist.clinicID)
        : clinics[0]
          ? String(clinics[0].clinicID)
          : '';

    return {
      clinicID: clinicId,
      dentistID: dentistId,
      patientID: '',
      patientNameFree: '',
      dueDate: toDateInput(new Date(Date.now() + 7 * 24 * 60 * 60 * 1000)),
      priority: 'normal',
      impressionType: '',
      clinicalNotes: '',
      specialInstructions: '',
      items: [emptyItem(products)],
    };
  };

  const openCreate = () => {
    setEditingId(null);
    setForm(buildEmptyForm());
    setFiles([]);
    setFormError(null);
    setFormOpen(true);
  };

  const openEdit = async (id: number) => {
    setFormError(null);
    try {
      const dto = await caseRequestsService.getById(id);
      setEditingId(dto.caseRequestID);
      setForm({
        clinicID: String(dto.clinicID),
        dentistID: String(dto.dentistID),
        patientID: dto.patientID ? String(dto.patientID) : '',
        patientNameFree: dto.patientName ?? '',
        dueDate: dto.dueDate.slice(0, 10),
        priority: dto.priority.toLowerCase(),
        impressionType: dto.impressionType ?? '',
        clinicalNotes: dto.clinicalNotes ?? '',
        specialInstructions: dto.specialInstructions ?? '',
        items: dto.items.map((item) => ({
          productID: String(item.productID),
          toothNumbers: item.toothNumbers,
          shadeID: item.shadeID ? String(item.shadeID) : '',
          shadeNote: item.shadeNote ?? item.shadeCode ?? '',
          quantity: item.quantity,
          unitPrice: item.unitPrice ?? '',
          notes: item.notes ?? '',
        })),
      });
      setFiles([]);
      setFormOpen(true);
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  const updateItem = (index: number, patch: Partial<RequestItemForm>) => {
    setForm((prev) =>
      prev
        ? {
            ...prev,
            items: prev.items.map((item, itemIndex) =>
              itemIndex === index ? { ...item, ...patch } : item,
            ),
          }
        : prev,
    );
  };

  const addItem = () => {
    setForm((prev) =>
      prev ? { ...prev, items: [...prev.items, emptyItem(products)] } : prev,
    );
  };

  const removeItem = (index: number) => {
    setForm((prev) =>
      prev
        ? {
            ...prev,
            items: prev.items.length === 1 ? prev.items : prev.items.filter((_, i) => i !== index),
          }
        : prev,
    );
  };

  const validateForm = (state: RequestFormState): string | null => {
    if (!state.dueDate) return t('validation.required', { field: t('requests.dueDate') });
    if (state.items.length === 0) return t('requests.itemsRequired');
    for (const item of state.items) {
      if (!item.productID) return t('requests.productRequired');
      if (!item.toothNumbers.trim()) return t('requests.teethRequired');
      if (!item.quantity || item.quantity <= 0) return t('requests.quantityRequired');
    }
    if (!state.patientID && !state.patientNameFree.trim()) {
      return t('requests.patientRequired');
    }
    return null;
  };

  const handleSubmit = async () => {
    if (!form) return;
    const validationError = validateForm(form);
    if (validationError) {
      setFormError(validationError);
      return;
    }

    setSubmitting(true);
    setFormError(null);
    try {
      const payload: CaseRequestPayload = {
        clinicID: form.clinicID ? Number(form.clinicID) : null,
        dentistID: form.dentistID ? Number(form.dentistID) : null,
        patientID: form.patientID ? Number(form.patientID) : null,
        patientNameFree: form.patientID ? null : form.patientNameFree.trim() || null,
        dueDate: form.dueDate,
        priority: PRIORITY_NUM[form.priority as keyof typeof PRIORITY_NUM] ?? 2,
        impressionType: form.impressionType || null,
        clinicalNotes: form.clinicalNotes.trim() || null,
        specialInstructions: form.specialInstructions.trim() || null,
        items: form.items.map((item) => {
          const product = products.find((p) => String(p.productID) === item.productID);
          return {
            productID: Number(item.productID),
            toothNumbers: item.toothNumbers,
            shadeID: item.shadeID ? Number(item.shadeID) : null,
            shadeNote: item.shadeNote.trim() || null,
            quantity: item.quantity,
            unitPrice: item.unitPrice === '' ? product?.basePrice ?? null : Number(item.unitPrice),
            notes: item.notes.trim() || null,
          };
        }),
      };

      const requestId = editingId
        ? (await caseRequestsService.update(editingId, payload), editingId)
        : await caseRequestsService.create(payload);

      let failedUploads = 0;
      for (const file of files) {
        try {
          await caseRequestsService.uploadAttachment(requestId, file);
        } catch {
          failedUploads += 1;
        }
      }

      setFormOpen(false);
      await reload();
      if (details && details.caseRequestID === requestId) {
        await loadDetails(requestId);
      }
      if (failedUploads > 0) {
        setActionError(t('requests.attachmentsUploadFailed', { count: failedUploads }));
      }
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const loadDetails = async (id: number) => {
    setDetailsLoading(true);
    setActionError(null);
    try {
      const dto = await caseRequestsService.getById(id);
      setDetails(dto);
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setDetailsLoading(false);
    }
  };

  const openDetails = (id: number) => {
    setDetails(null);
    setDetailsOpen(true);
    void loadDetails(id);
  };

  const handleAccept = async () => {
    if (!acceptTarget) return;
    setAccepting(true);
    setActionError(null);
    try {
      await caseRequestsService.accept(acceptTarget.caseRequestID);
      setAcceptTarget(null);
      await reload();
      await loadDetails(acceptTarget.caseRequestID);
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setAccepting(false);
    }
  };

  const handleReject = async () => {
    if (!rejectTarget) return;
    if (!rejectReason.trim()) {
      setActionError(t('requests.rejectionReasonRequired'));
      return;
    }
    setRejecting(true);
    setActionError(null);
    try {
      await caseRequestsService.reject(rejectTarget.caseRequestID, rejectReason.trim());
      setRejectTarget(null);
      setRejectReason('');
      await reload();
      await loadDetails(rejectTarget.caseRequestID);
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setRejecting(false);
    }
  };

  const handleCancel = async () => {
    if (!cancelTarget) return;
    setCancelling(true);
    setActionError(null);
    try {
      await caseRequestsService.cancel(cancelTarget.caseRequestID);
      setCancelTarget(null);
      await reload();
      await loadDetails(cancelTarget.caseRequestID);
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setCancelling(false);
    }
  };

  const handleDeleteAttachment = async () => {
    if (!details || attachmentTarget == null) return;
    setDeletingAttachment(true);
    setActionError(null);
    try {
      await caseRequestsService.deleteAttachment(details.caseRequestID, attachmentTarget);
      setAttachmentTarget(null);
      await loadDetails(details.caseRequestID);
      await reload();
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setDeletingAttachment(false);
    }
  };

  const statusTabs = [
    { value: 'all', label: t('common.all') },
    { value: 'submitted', label: t('requests.statuses.submitted') },
    { value: 'accepted', label: t('requests.statuses.accepted') },
    { value: 'rejected', label: t('requests.statuses.rejected') },
    { value: 'cancelled', label: t('requests.statuses.cancelled') },
  ];

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">{t('requests.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('requests.subtitle')}</p>
        </div>
        {canCreate && (
          <Button onClick={openCreate}>
            <Plus className="me-2 h-4 w-4" />
            {t('requests.newRequest')}
          </Button>
        )}
      </div>

      <Card>
        <CardContent className="p-4">
          <div className="flex flex-wrap items-center gap-3">
            <div className="relative flex-1 min-w-[220px] max-w-sm">
              <Search
                className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
              />
              <Input
                placeholder={t('requests.search')}
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                className="ps-10"
              />
            </div>
            <div className="flex flex-wrap gap-1">
              {statusTabs.map((tab) => (
                <Button
                  key={tab.value}
                  size="sm"
                  variant={statusFilter === tab.value ? 'default' : 'outline'}
                  onClick={() => setStatusFilter(tab.value)}
                >
                  {tab.label}
                </Button>
              ))}
            </div>
          </div>
        </CardContent>
      </Card>

      {actionError && !detailsOpen && (
        <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
          {actionError}
        </div>
      )}

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}

      {!loading && !error && (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="text-start">{t('requests.requestNumber')}</TableHead>
                  <TableHead className="text-start">{t('requests.patient')}</TableHead>
                  <TableHead className="text-start">{t('requests.dentist')}</TableHead>
                  <TableHead className="text-start">{t('requests.clinic')}</TableHead>
                  <TableHead className="text-start">{t('requests.product')}</TableHead>
                  <TableHead className="text-start">{t('requests.status')}</TableHead>
                  <TableHead className="text-start">{t('requests.priority')}</TableHead>
                  <TableHead className="text-start">{t('requests.dueDate')}</TableHead>
                  <TableHead className="text-start">{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={9} className="text-center py-8 text-muted-foreground">
                      {t('common.noData')}
                    </TableCell>
                  </TableRow>
                ) : (
                  filtered.map((request) => (
                    <TableRow key={request.caseRequestID}>
                      <TableCell className="font-medium">{request.requestNumber}</TableCell>
                      <TableCell>{request.patientName || '—'}</TableCell>
                      <TableCell>{request.dentistName || '—'}</TableCell>
                      <TableCell>{request.clinicName || '—'}</TableCell>
                      <TableCell>{request.productName || '—'}</TableCell>
                      <TableCell>
                        <Badge variant="outline" className={STATUS_STYLES[request.status]}>
                          {t(`requests.statuses.${request.status.toLowerCase()}`)}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        <Badge variant="outline" className={PRIORITY_STYLES[request.priority]}>
                          {t(`requests.priorities.${request.priority.toLowerCase()}`)}
                        </Badge>
                      </TableCell>
                      <TableCell className="tabular-nums">{date(request.dueDate)}</TableCell>
                      <TableCell>
                        <div className="flex items-center gap-1">
                          <Button variant="ghost" size="icon" onClick={() => openDetails(request.caseRequestID)}>
                            <Eye className="w-4 h-4" />
                          </Button>
                          {canUpdate && request.status === 'Submitted' && (
                            <Button variant="ghost" size="icon" onClick={() => void openEdit(request.caseRequestID)}>
                              <Pencil className="w-4 h-4" />
                            </Button>
                          )}
                        </div>
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <Dialog open={formOpen} onOpenChange={(open) => !submitting && setFormOpen(open)}>
        <DialogContent className="sm:max-w-5xl max-h-[92vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>
              {editingId ? t('requests.editRequest') : t('requests.newRequest')}
            </DialogTitle>
          </DialogHeader>

          {form && (
            <div className="space-y-5">
              {formError && (
                <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                  {formError}
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label>{t('requests.clinic')}</Label>
                  <select
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    value={form.clinicID}
                    disabled={Boolean(linkedClinicId)}
                    onChange={(event) => setForm({ ...form, clinicID: event.target.value })}
                  >
                    <option value="">{t('common.select')}</option>
                    {clinics.map((clinic) => (
                      <option key={clinic.clinicID} value={clinic.clinicID}>
                        {clinic.clinicName}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.dentist')}</Label>
                  <select
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    value={form.dentistID}
                    disabled={Boolean(linkedDentistId)}
                    onChange={(event) => {
                      const value = event.target.value;
                      const selected = dentists.find((d) => String(d.dentistID) === value);
                      setForm({
                        ...form,
                        dentistID: value,
                        clinicID:
                          linkedClinicId || !selected?.clinicID
                            ? form.clinicID
                            : String(selected.clinicID),
                      });
                    }}
                  >
                    <option value="">{t('common.select')}</option>
                    {dentists.map((dentist) => (
                      <option key={dentist.dentistID} value={dentist.dentistID}>
                        {dentist.fullName || `${dentist.firstName} ${dentist.lastName}`}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.patient')}</Label>
                  <select
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    value={form.patientID}
                    onChange={(event) => setForm({ ...form, patientID: event.target.value })}
                  >
                    <option value="">{t('requests.patientFree')}</option>
                    {patients.map((patient) => (
                      <option key={patient.patientID} value={patient.patientID}>
                        {patient.fullName || `${patient.firstName} ${patient.lastName}`}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.patientNameFree')}</Label>
                  <Input
                    value={form.patientNameFree}
                    disabled={Boolean(form.patientID)}
                    onChange={(event) => setForm({ ...form, patientNameFree: event.target.value })}
                    placeholder={t('requests.patientNamePlaceholder')}
                  />
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.dueDate')}</Label>
                  <Input
                    type="date"
                    value={form.dueDate}
                    min={toDateInput(new Date(Date.now() + 24 * 60 * 60 * 1000))}
                    onChange={(event) => setForm({ ...form, dueDate: event.target.value })}
                  />
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.priority')}</Label>
                  <select
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    value={form.priority}
                    onChange={(event) => setForm({ ...form, priority: event.target.value })}
                  >
                    {(['low', 'normal', 'high', 'urgent'] as const).map((priority) => (
                      <option key={priority} value={priority}>
                        {t(`requests.priorities.${priority}`)}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.impressionType')}</Label>
                  <Input
                    value={form.impressionType}
                    onChange={(event) => setForm({ ...form, impressionType: event.target.value })}
                    placeholder={t('requests.impressionPlaceholder')}
                  />
                </div>
              </div>

              <div className="space-y-3">
                <div className="flex items-center justify-between">
                  <Label className="text-base">{t('requests.items')}</Label>
                  <Button type="button" size="sm" variant="outline" onClick={addItem}>
                    <Plus className="me-1 h-4 w-4" />
                    {t('requests.addItem')}
                  </Button>
                </div>

                {form.items.map((item, index) => (
                  <div key={index} className="rounded-lg border p-3 space-y-3">
                    <div className="flex items-center justify-between">
                      <span className="text-sm font-medium">
                        {t('requests.item')} {index + 1}
                      </span>
                      {form.items.length > 1 && (
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          onClick={() => removeItem(index)}
                          title={t('requests.removeItem')}
                        >
                          <Trash2 className="w-4 h-4 text-destructive" />
                        </Button>
                      )}
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
                      <div className="space-y-2">
                        <Label>{t('requests.product')}</Label>
                        <select
                          className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                          value={item.productID}
                          onChange={(event) => {
                            const value = event.target.value;
                            const product = products.find((p) => String(p.productID) === value);
                            updateItem(index, {
                              productID: value,
                              unitPrice: product?.basePrice ?? item.unitPrice,
                            });
                          }}
                        >
                          <option value="">{t('common.select')}</option>
                          {products.map((product) => (
                            <option key={product.productID} value={product.productID}>
                              {product.productName}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div className="space-y-2">
                        <Label>{t('requests.shade')}</Label>
                        <select
                          className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                          value={item.shadeID}
                          onChange={(event) => {
                            const value = event.target.value;
                            const shade = shades.find((s) => String(s.shadeID) === value);
                            updateItem(index, {
                              shadeID: value,
                              shadeNote: shade?.shadeCode ?? item.shadeNote,
                            });
                          }}
                        >
                          <option value="">{t('common.select')}</option>
                          {shades.map((shade) => (
                            <option key={shade.shadeID} value={shade.shadeID}>
                              {shade.system} - {shade.shadeCode}
                            </option>
                          ))}
                        </select>
                      </div>
                      <div className="space-y-2">
                        <Label>{t('common.quantity')}</Label>
                        <Input
                          type="number"
                          min={1}
                          max={255}
                          value={item.quantity}
                          onChange={(event) =>
                            updateItem(index, { quantity: Number(event.target.value) || 1 })
                          }
                        />
                      </div>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                      <div className="space-y-2">
                        <Label>{t('requests.unitPrice')}</Label>
                        <Input
                          type="number"
                          min={0}
                          step="0.01"
                          value={item.unitPrice}
                          onChange={(event) =>
                            updateItem(index, {
                              unitPrice: event.target.value === '' ? '' : Number(event.target.value),
                            })
                          }
                        />
                      </div>
                      <div className="space-y-2">
                        <Label>{t('requests.itemNotes')}</Label>
                        <Input
                          value={item.notes}
                          onChange={(event) => updateItem(index, { notes: event.target.value })}
                          placeholder={t('requests.itemNotesPlaceholder')}
                        />
                      </div>
                    </div>

                    <div className="space-y-2">
                      <Label>{t('requests.teeth')}</Label>
                      <ToothPicker
                        value={item.toothNumbers}
                        onChange={(value) => updateItem(index, { toothNumbers: value })}
                        disabled={submitting}
                      />
                    </div>
                  </div>
                ))}
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label>{t('requests.clinicalNotes')}</Label>
                  <Textarea
                    value={form.clinicalNotes}
                    onChange={(event) => setForm({ ...form, clinicalNotes: event.target.value })}
                    rows={3}
                  />
                </div>
                <div className="space-y-2">
                  <Label>{t('requests.specialInstructions')}</Label>
                  <Textarea
                    value={form.specialInstructions}
                    onChange={(event) =>
                      setForm({ ...form, specialInstructions: event.target.value })
                    }
                    rows={3}
                  />
                </div>
              </div>

              <div className="space-y-2">
                <Label>{t('requests.attachments')}</Label>
                <Input
                  type="file"
                  multiple
                  onChange={(event) => {
                    const selected = Array.from(event.target.files ?? []);
                    setFiles((prev) => [...prev, ...selected]);
                    event.target.value = '';
                  }}
                />
                <p className="text-xs text-muted-foreground">{t('requests.attachmentsHint')}</p>
                {files.length > 0 && (
                  <ul className="space-y-1">
                    {files.map((file, index) => (
                      <li
                        key={`${file.name}-${index}`}
                        className="flex items-center justify-between text-sm"
                      >
                        <span className="truncate">
                          <Paperclip className="me-1 inline h-3 w-3" />
                          {file.name} ({formatFileSize(file.size)})
                        </span>
                        <Button
                          type="button"
                          variant="ghost"
                          size="sm"
                          onClick={() => setFiles((prev) => prev.filter((_, i) => i !== index))}
                        >
                          {t('common.delete')}
                        </Button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" onClick={() => setFormOpen(false)} disabled={submitting}>
              {t('common.cancel')}
            </Button>
            <Button onClick={() => void handleSubmit()} disabled={submitting}>
              {submitting ? t('common.saving') : t('common.save')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={detailsOpen} onOpenChange={setDetailsOpen}>
        <DialogContent className="sm:max-w-4xl max-h-[92vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>{t('requests.requestDetails')}</DialogTitle>
          </DialogHeader>

          {actionError && (
            <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
              {actionError}
            </div>
          )}

          {detailsLoading || !details ? (
            <LoadingState />
          ) : (
            <div className="space-y-5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-semibold">{details.requestNumber}</span>
                <Badge variant="outline" className={STATUS_STYLES[details.status]}>
                  {t(`requests.statuses.${details.status.toLowerCase()}`)}
                </Badge>
                <Badge variant="outline" className={PRIORITY_STYLES[details.priority]}>
                  {t(`requests.priorities.${details.priority.toLowerCase()}`)}
                </Badge>
                {details.caseNumber && (
                  <Badge variant="secondary">
                    {t('requests.caseNumber')}: {details.caseNumber}
                  </Badge>
                )}
              </div>

              <div className="grid grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-muted-foreground">{t('requests.clinic')}</p>
                  <p className="font-medium">{details.clinicName}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.dentist')}</p>
                  <p className="font-medium">{details.dentistName}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.patient')}</p>
                  <p className="font-medium">{details.patientName || '—'}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.submittedAt')}</p>
                  <p className="font-medium">{dateTime(details.submittedAt)}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.dueDate')}</p>
                  <p className="font-medium tabular-nums">{date(details.dueDate)}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.impressionType')}</p>
                  <p className="font-medium">{details.impressionType || '—'}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.requestedBy')}</p>
                  <p className="font-medium">{details.requestedByName || '—'}</p>
                </div>
                <div>
                  <p className="text-muted-foreground">{t('requests.reviewedBy')}</p>
                  <p className="font-medium">{details.reviewedByName || '—'}</p>
                </div>
              </div>

              {details.rejectionReason && (
                <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm">
                  <p className="font-medium text-destructive">{t('requests.rejectionReason')}</p>
                  <p>{details.rejectionReason}</p>
                </div>
              )}

              {details.clinicalNotes && (
                <div>
                  <p className="text-sm text-muted-foreground">{t('requests.clinicalNotes')}</p>
                  <p className="text-sm whitespace-pre-wrap">{details.clinicalNotes}</p>
                </div>
              )}
              {details.specialInstructions && (
                <div>
                  <p className="text-sm text-muted-foreground">{t('requests.specialInstructions')}</p>
                  <p className="text-sm whitespace-pre-wrap">{details.specialInstructions}</p>
                </div>
              )}

              <div>
                <p className="text-sm font-medium mb-2">{t('requests.items')}</p>
                <div className="rounded-md border">
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('requests.product')}</TableHead>
                        <TableHead>{t('requests.teeth')}</TableHead>
                        <TableHead>{t('requests.shade')}</TableHead>
                        <TableHead>{t('common.quantity')}</TableHead>
                        <TableHead>{t('requests.unitPrice')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {details.items.map((item) => (
                        <TableRow key={item.caseRequestItemID}>
                          <TableCell>{item.productName}</TableCell>
                          <TableCell><ToothNumbersDisplay value={item.toothNumbers} /></TableCell>
                          <TableCell>{item.shadeCode || item.shadeNote || '—'}</TableCell>
                          <TableCell className="tabular-nums">{number(item.quantity)}</TableCell>
                          <TableCell className="tabular-nums">{item.unitPrice != null ? money(item.unitPrice) : '—'}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </div>
              </div>

              {details.items.some((item) => parseTeeth(item.toothNumbers).length > 0) && (
                <ToothStatusChart states={deriveRequestToothStates(details)} />
              )}

              <div>
                <p className="text-sm font-medium mb-2">{t('requests.attachments')}</p>
                {details.attachments.length === 0 ? (
                  <p className="text-sm text-muted-foreground">{t('requests.noAttachments')}</p>
                ) : (
                  <ul className="space-y-2">
                    {details.attachments.map((attachment) => (
                      <li
                        key={attachment.attachmentID}
                        className="flex items-center justify-between gap-2 rounded-md border px-3 py-2 text-sm"
                      >
                        <a
                          href={attachmentHref(attachment.url)}
                          target="_blank"
                          rel="noreferrer"
                          className="flex items-center gap-2 text-primary hover:underline truncate"
                        >
                          {attachment.contentType.startsWith('image/') ? (
                            <img
                              src={attachmentHref(attachment.url)}
                              alt={attachment.fileName}
                              className="h-8 w-8 rounded object-cover"
                            />
                          ) : (
                            <FileText className="w-4 h-4" />
                          )}
                          <span className="truncate">{attachment.fileName}</span>
                          <span className="text-xs text-muted-foreground">
                            {formatFileSize(attachment.fileSize)}
                          </span>
                        </a>
                        {canUpdate && details.status === 'Submitted' && (
                          <Button
                            variant="ghost"
                            size="icon"
                            onClick={() => setAttachmentTarget(attachment.attachmentID)}
                          >
                            <Trash2 className="w-4 h-4 text-destructive" />
                          </Button>
                        )}
                      </li>
                    ))}
                  </ul>
                )}
              </div>

              <DialogFooter className="gap-2">
                {canUpdate && details.status === 'Submitted' && (
                  <Button variant="outline" onClick={() => void openEdit(details.caseRequestID)}>
                    <Pencil className="me-1 h-4 w-4" />
                    {t('common.edit')}
                  </Button>
                )}
                {details.status === 'Submitted' && (canUpdate || canReview) && (
                  <Button variant="outline" onClick={() => setCancelTarget(details)}>
                    <Ban className="me-1 h-4 w-4" />
                    {t('requests.cancelRequest')}
                  </Button>
                )}
                {canReview && details.status === 'Submitted' && (
                  <>
                    <Button variant="outline" onClick={() => setRejectTarget(details)}>
                      <XCircle className="me-1 h-4 w-4" />
                      {t('requests.reject')}
                    </Button>
                    <Button onClick={() => setAcceptTarget(details)}>
                      <CheckCircle2 className="me-1 h-4 w-4" />
                      {t('requests.accept')}
                    </Button>
                  </>
                )}
              </DialogFooter>
            </div>
          )}
        </DialogContent>
      </Dialog>

      <Dialog
        open={Boolean(rejectTarget)}
        onOpenChange={(open) => {
          if (!open && !rejecting) {
            setRejectTarget(null);
            setRejectReason('');
          }
        }}
      >
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>{t('requests.rejectRequest')}</DialogTitle>
          </DialogHeader>
          <div className="space-y-2">
            <Label>{t('requests.rejectionReason')}</Label>
            <Textarea
              value={rejectReason}
              onChange={(event) => setRejectReason(event.target.value)}
              rows={4}
              placeholder={t('requests.rejectionReasonPlaceholder')}
            />
          </div>
          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => {
                setRejectTarget(null);
                setRejectReason('');
              }}
              disabled={rejecting}
            >
              {t('common.cancel')}
            </Button>
            <Button variant="destructive" onClick={() => void handleReject()} disabled={rejecting}>
              {rejecting ? t('common.saving') : t('requests.reject')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={Boolean(acceptTarget)}
        onOpenChange={(open) => !open && setAcceptTarget(null)}
        title={t('requests.acceptRequest')}
        description={t('requests.acceptConfirm', { number: acceptTarget?.requestNumber ?? '' })}
        confirmLabel={t('requests.accept')}
        loading={accepting}
        destructive={false}
        onConfirm={() => void handleAccept()}
      />

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        onOpenChange={(open) => !open && setCancelTarget(null)}
        title={t('requests.cancelRequest')}
        description={t('requests.cancelConfirm', { number: cancelTarget?.requestNumber ?? '' })}
        confirmLabel={t('requests.cancelRequest')}
        loading={cancelling}
        onConfirm={() => void handleCancel()}
      />

      <ConfirmDialog
        open={attachmentTarget != null}
        onOpenChange={(open) => !open && setAttachmentTarget(null)}
        title={t('requests.deleteAttachment')}
        description={t('requests.deleteAttachmentConfirm')}
        loading={deletingAttachment}
        onConfirm={() => void handleDeleteAttachment()}
      />
    </div>
  );
}

/**
 * Requests carry no production steps, so the tooth map reflects the request
 * lifecycle instead: rejected/cancelled teeth are excluded, accepted teeth are
 * in progress, and everything still under review is selected for work.
 */
function deriveRequestToothStates(request: CaseRequestDto): Record<number, ToothState> {
  const status = request.status.toLowerCase();
  const state: ToothState =
    status === 'rejected' || status === 'cancelled'
      ? 'excluded'
      : status === 'accepted'
        ? 'inProgress'
        : 'selected';

  const result: Record<number, ToothState> = {};
  for (const item of request.items) {
    for (const tooth of parseTeeth(item.toothNumbers)) result[tooth] = state;
  }
  return result;
}

export function RequestItemsPreview({ items }: { items: CaseRequestItemDto[] }) {
  return (
    <div className="flex flex-wrap gap-2">
      {items.map((item) => (
        <Badge key={item.caseRequestItemID} variant="outline" className="gap-1.5">
          <span>{item.productName}</span>
          <ToothNumbersDisplay value={item.toothNumbers} size="sm" />
        </Badge>
      ))}
    </div>
  );
}

export function AttachmentLinks({ attachments }: { attachments: CaseRequestAttachmentDto[] }) {
  if (attachments.length === 0) return null;
  return (
    <div className="flex flex-wrap gap-2">
      {attachments.map((attachment) => (
        <a
          key={attachment.attachmentID}
          href={attachmentHref(attachment.url)}
          target="_blank"
          rel="noreferrer"
          className="text-xs text-primary hover:underline"
        >
          {attachment.fileName}
        </a>
      ))}
    </div>
  );
}
