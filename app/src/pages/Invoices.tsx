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
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Eye } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { invoicesService, clinicsService } from '@/api/services';
import { mapInvoice, mapInvoiceListItem, mapClinic } from '@/api/mappers';
import type { Invoice, Clinic } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

const STATUS_COLORS: Record<string, string> = {
  draft: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-400',
  sent: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  paid: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
  partial: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
  overdue: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  cancelled: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-400',
};

export default function Invoices() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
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
  const [deleteTarget, setDeleteTarget] = useState<Invoice | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = invoices.filter(
    (i) =>
      search === '' ||
      i.invoiceNumber.toLowerCase().includes(search.toLowerCase()) ||
      i.clinicName.toLowerCase().includes(search.toLowerCase()),
  );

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
    try {
      const full = await invoicesService.getById(inv.id);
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
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('invoices.title')}</h1>
        <Button onClick={() => { setFormError(null); setDialogOpen(true); }}>
          <Plus className="w-4 h-4 mr-2" />
          {t('invoices.newInvoice')}
        </Button>
      </div>

      <Card>
        <CardContent className="p-4">
          <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
            <div className="relative flex-1 max-w-sm">
              <Search className={cn('absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground', isRTL ? 'right-3' : 'left-3')} />
              <Input
                placeholder={t('common.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className={isRTL ? 'pr-10' : 'pl-10'}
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
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.invoiceNumber')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.clinic')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.date')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.total')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.paid')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.balance')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.status')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.map((inv) => (
                  <TableRow key={inv.id}>
                    <TableCell className="font-medium">{inv.invoiceNumber}</TableCell>
                    <TableCell>{inv.clinicName}</TableCell>
                    <TableCell>{inv.date}</TableCell>
                    <TableCell>${inv.total.toLocaleString()}</TableCell>
                    <TableCell className="text-green-600">${inv.paid.toLocaleString()}</TableCell>
                    <TableCell className={inv.balance > 0 ? 'text-red-600' : ''}>${inv.balance.toLocaleString()}</TableCell>
                    <TableCell>
                      <Badge variant="outline" className={STATUS_COLORS[inv.status]}>{t(`invoices.statuses.${inv.status}`)}</Badge>
                    </TableCell>
                    <TableCell>
                      <div className={cn('flex items-center gap-1', isRTL && 'flex-row-reverse')}>
                        <Dialog>
                          <DialogTrigger asChild>
                            <Button variant="ghost" size="icon" onClick={() => openDetails(inv)}>
                              <Eye className="w-4 h-4" />
                            </Button>
                          </DialogTrigger>
                          <DialogContent className="max-w-2xl">
                            <DialogHeader>
                              <DialogTitle>{t('invoices.title')} - {inv.invoiceNumber}</DialogTitle>
                            </DialogHeader>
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
  const { isRTL } = useLanguage();
  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.clinic')}</label>
          <p className="font-medium">{invoice.clinicName}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.date')}</label>
          <p className="font-medium">{invoice.date}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.dueDate')}</label>
          <p className="font-medium">{invoice.dueDate}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('invoices.status')}</label>
          <Badge variant="outline" className={STATUS_COLORS[invoice.status]}>{t(`invoices.statuses.${invoice.status}`)}</Badge>
        </div>
      </div>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className={isRTL ? 'text-right' : ''}>{t('common.description')}</TableHead>
            <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.total')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {invoice.items.map((item) => (
            <TableRow key={item.id}>
              <TableCell>{item.description}</TableCell>
              <TableCell>${item.total.toLocaleString()}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
        <div className="space-y-1 text-right">
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.subtotal')}</span>
            <span>${invoice.subtotal.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.tax')}</span>
            <span>${invoice.tax.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.discount')}</span>
            <span className="text-red-500">-${invoice.discount.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8 font-bold text-lg', isRTL && 'flex-row-reverse')}>
            <span>{t('invoices.total')}</span>
            <span>${invoice.total.toLocaleString()}</span>
          </div>
        </div>
      </div>
    </div>
  );
}
