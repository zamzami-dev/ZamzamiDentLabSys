import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger,
} from '@/components/ui/dialog';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { useFormat } from '@/hooks/useFormat';
import { Plus, Search, Eye } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { invoicesService, clinicsService } from '@/api/services';
import { mapInvoice, mapInvoiceListItem, mapClinic } from '@/api/mappers';
import type { Invoice, Clinic } from '@/types';
import type { InvoiceDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';
import { ExportButtons } from '@/features/printing/ExportButtons';
import { DocumentActions } from '@/features/printing/DocumentActions';
import { buildInvoicePrintModel } from '@/features/printing/documentModels';
import type { PrintColumn } from '@/features/printing/types';

const STATUS_COLORS: Record<string, string> = {
  draft: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-400',
  sent: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  paid: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
  partial: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
  overdue: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  cancelled: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-400',
};

export default function Invoices() {
  const { t, i18n } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Invoice[]>(
    async () => (await invoicesService.list(labId)).map(mapInvoiceListItem),
    [labId],
  );
  const { data: clinicsData } = useAsyncData<Clinic[]>(
    async () => (await clinicsService.list(labId)).map(mapClinic),
    [labId],
  );

  const invoices = data ?? [];
  const clinics = clinicsData ?? [];
  const clinicOptions = clinics.map((c) => ({ value: String(c.id), label: c.name }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [selected, setSelected] = useState<Invoice | null>(null);
  const [selectedDto, setSelectedDto] = useState<InvoiceDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Invoice | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = invoices.filter(
    (i) =>
      search === '' ||
      i.invoiceNumber.toLowerCase().includes(search.toLowerCase()) ||
      i.clinicName.toLowerCase().includes(search.toLowerCase()),
  );

  const invoiceColumns: PrintColumn[] = [
    { key: 'invoiceNumber', label: t('invoices.invoiceNumber') },
    { key: 'clinicName', label: t('invoices.clinic') },
    { key: 'date', label: t('invoices.date') },
    { key: 'dueDate', label: t('invoices.dueDate') },
    { key: 'total', label: t('invoices.total'), align: 'end', format: (v) => money(Number(v)) },
    { key: 'paid', label: t('invoices.paid'), align: 'end', format: (v) => money(Number(v)) },
    { key: 'balance', label: t('invoices.balance'), align: 'end', format: (v) => money(Number(v)) },
    {
      key: 'status',
      label: t('invoices.status'),
      format: (v) => t(`invoices.statuses.${v}`, String(v)),
    },
  ];

  const fields: FieldDef[] = [
    { name: 'clinicID', label: t('invoices.clinic'), type: 'select', options: clinicOptions, required: true },
    { name: 'dueDate', label: t('invoices.dueDate'), type: 'date', required: true, dateAfterToday: true },
    { name: 'taxAmount', label: t('invoices.tax'), type: 'number', min: 0 },
    { name: 'discountAmount', label: t('invoices.discount'), type: 'number', min: 0 },
    { name: 'description', label: t('common.description'), type: 'text', required: true, maxLength: 250 },
    { name: 'quantity', label: t('common.quantity'), type: 'number', required: true, min: 0.01 },
    { name: 'unitPrice', label: t('materials.unitPrice'), type: 'number', required: true, min: 0 },
  ];

  const initialValues = {
    clinicID: '',
    dueDate: new Date().toISOString().slice(0, 10),
    taxAmount: 0,
    discountAmount: 0,
    description: '',
    quantity: 1,
    unitPrice: 0,
  };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        clinicID: Number(values.clinicID),
        dueDate: String(values.dueDate ?? ''),
        taxAmount: Number(values.taxAmount ?? 0),
        discountAmount: Number(values.discountAmount ?? 0),
        lines: [
          {
            description: String(values.description ?? ''),
            quantity: Number(values.quantity ?? 1),
            unitPrice: Number(values.unitPrice ?? 0),
            discountPct: 0,
          },
        ],
      };
      await invoicesService.create(payload);
      setDialogOpen(false);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const openDetails = async (inv: Invoice) => {
    setSelected(inv);
    setSelectedDto(null);
    try {
      const full = await invoicesService.getById(inv.id);
      setSelectedDto(full);
      setSelected(mapInvoice(full));
    } catch (err) {
      setFormError(getErrorMessage(err));
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await invoicesService.delete(deleteTarget.id);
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
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('invoices.title')}</h1>
        <div className="flex items-center gap-2">
          <ExportButtons
            title={t('invoices.title')}
            columns={invoiceColumns}
            rows={filtered as unknown as Record<string, unknown>[]}
            fileName={t('invoices.title')}
          />
          <Button onClick={() => { setFormError(null); setDialogOpen(true); }}>
            <Plus className="me-2 h-4 w-4" />
            {t('invoices.newInvoice')}
          </Button>
        </div>
      </div>

      <Card>
        <CardContent className="p-4">
          <div className="flex items-center gap-4">
            <div className="relative max-w-sm flex-1">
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

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && filtered.length === 0 && <EmptyState />}

      {!loading && !error && filtered.length > 0 && (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('invoices.invoiceNumber')}</TableHead>
                  <TableHead>{t('invoices.clinic')}</TableHead>
                  <TableHead>{t('invoices.date')}</TableHead>
                  <TableHead className="text-end">{t('invoices.total')}</TableHead>
                  <TableHead className="text-end">{t('invoices.paid')}</TableHead>
                  <TableHead className="text-end">{t('invoices.balance')}</TableHead>
                  <TableHead>{t('invoices.status')}</TableHead>
                  <TableHead>{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.map((inv) => (
                  <TableRow key={inv.id}>
                    <TableCell className="font-medium">{inv.invoiceNumber}</TableCell>
                    <TableCell>{inv.clinicName}</TableCell>
                    <TableCell className="tabular-nums">{date(inv.date)}</TableCell>
                    <TableCell className="text-end tabular-nums">{money(inv.total)}</TableCell>
                    <TableCell className="text-end tabular-nums text-green-600">{money(inv.paid)}</TableCell>
                    <TableCell className={`text-end tabular-nums ${inv.balance > 0 ? 'text-red-600' : ''}`}>{money(inv.balance)}</TableCell>
                    <TableCell>
                      <Badge variant="outline" className={STATUS_COLORS[inv.status]}>{t(`invoices.statuses.${inv.status}`)}</Badge>
                    </TableCell>
                    <TableCell>
                      <div className="flex items-center gap-1">
                        <Dialog>
                          <DialogTrigger asChild>
                            <Button variant="ghost" size="icon" onClick={() => openDetails(inv)}>
                              <Eye className="w-4 h-4" />
                            </Button>
                          </DialogTrigger>
                          <DialogContent className="sm:max-w-2xl">
                            <DialogHeader>
                              <DialogTitle>{t('invoices.title')} - {inv.invoiceNumber}</DialogTitle>
                            </DialogHeader>
                            {selectedDto && (
                              <div className="flex justify-end">
                                <DocumentActions
                                  document={buildInvoicePrintModel(selectedDto, i18n.language)}
                                  showLabels
                                />
                              </div>
                            )}
                            {selected && <InvoiceDetails invoice={selected} />}
                          </DialogContent>
                        </Dialog>
                        <Button
                          variant="ghost"
                          size="sm"
                          className="text-destructive"
                          disabled={inv.paid > 0}
                          title={inv.paid > 0 ? t('invoices.cannotDeletePaid') : undefined}
                          onClick={() => setDeleteTarget(inv)}
                        >
                          {t('common.delete')}
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={t('invoices.newInvoice')}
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
        description={t('common.deleteConfirm', { name: deleteTarget?.invoiceNumber ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}

function InvoiceDetails({ invoice }: { invoice: Invoice }) {
  const { t } = useTranslation();
  const { money, date } = useFormat();
  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.clinic')}</label>
          <p className="font-medium">{invoice.clinicName}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.date')}</label>
          <p className="font-medium tabular-nums">{date(invoice.date)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.dueDate')}</label>
          <p className="font-medium tabular-nums">{date(invoice.dueDate)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.status')}</label>
          <Badge variant="outline" className={STATUS_COLORS[invoice.status]}>{t(`invoices.statuses.${invoice.status}`)}</Badge>
        </div>
      </div>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>{t('common.description')}</TableHead>
            <TableHead className="text-end">{t('invoices.total')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {invoice.items.map((item) => (
            <TableRow key={item.id}>
              <TableCell>{item.description}</TableCell>
              <TableCell className="text-end tabular-nums">{money(item.total)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <div className="flex justify-end">
        <div className="space-y-1 text-end">
          <div className="flex justify-between gap-8">
            <span className="text-muted-foreground">{t('invoices.subtotal')}</span>
            <span className="tabular-nums">{money(invoice.subtotal)}</span>
          </div>
          <div className="flex justify-between gap-8">
            <span className="text-muted-foreground">{t('invoices.tax')}</span>
            <span className="tabular-nums">{money(invoice.tax)}</span>
          </div>
          <div className="flex justify-between gap-8">
            <span className="text-muted-foreground">{t('invoices.discount')}</span>
            <span className="tabular-nums text-red-500">{money(-invoice.discount)}</span>
          </div>
          <div className="flex justify-between gap-8 text-lg font-bold">
            <span>{t('invoices.total')}</span>
            <span className="tabular-nums">{money(invoice.total)}</span>
          </div>
        </div>
      </div>
    </div>
  );
}
