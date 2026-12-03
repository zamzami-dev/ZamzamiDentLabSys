import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { paymentsService, invoicesService } from '@/api/services';
import { mapPayment, PAYMENT_METHOD_NUM } from '@/api/mappers';
import type { Payment, Invoice } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Payments() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const methodOptions = (['cash', 'check', 'bank', 'card', 'other'] as const).map((value) => ({
    value,
    label: t(`payments.methods.${value}`),
  }));

  const { data, loading, error, reload } = useAsyncData<Payment[]>(
    async () => (await paymentsService.list(labId)).map(mapPayment),
    [labId],
  );
  const { data: invoicesData } = useAsyncData<Invoice[]>(
    async () => (await invoicesService.list(labId)).map((dto) => ({
      id: dto.invoiceID,
      invoiceNumber: dto.invoiceNumber,
      clinicId: 0,
      clinicName: dto.clinicName,
      date: dto.invoiceDate,
      dueDate: dto.dueDate,
      subtotal: dto.totalAmount,
      tax: 0,
      discount: 0,
      total: dto.totalAmount,
      paid: dto.totalAmount - dto.balance,
      balance: dto.balance,
      status: (dto.status === 'Paid' ? 'paid' : dto.status === 'PartiallyPaid' ? 'partial' : dto.status === 'Sent' ? 'sent' : dto.status === 'Overdue' ? 'overdue' : dto.status === 'Cancelled' ? 'cancelled' : 'draft') as Invoice['status'],
      items: [],
    })),
    [labId],
  );

  const payments = data ?? [];
  const invoices = invoicesData ?? [];
  const invoiceOptions = invoices
    .filter((inv) => inv.balance > 0)
    .map((inv) => ({ value: String(inv.id), label: `${inv.invoiceNumber} (${inv.clinicName})` }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const filtered = payments.filter(
    (p) =>
      search === '' ||
      p.invoiceNumber.toLowerCase().includes(search.toLowerCase()) ||
      p.clinicName.toLowerCase().includes(search.toLowerCase()),
  );

  const methodColors: Record<string, string> = {
    cash: 'bg-green-100 text-green-700',
    check: 'bg-blue-100 text-blue-700',
    bank: 'bg-purple-100 text-purple-700',
    card: 'bg-cyan-100 text-cyan-700',
    other: 'bg-gray-100 text-gray-700',
  };

  const fields: FieldDef[] = [
    { name: 'invoiceID', label: t('common.invoice'), type: 'select', options: invoiceOptions, required: true },
    { name: 'amount', label: t('payments.amount'), type: 'number', required: true, min: 0.01 },
    { name: 'method', label: t('payments.paymentMethod'), type: 'select', options: methodOptions, required: true },
    { name: 'reference', label: t('payments.reference'), type: 'text', maxLength: 100 },
    { name: 'notes', label: t('payments.notes'), type: 'textarea', maxLength: 500 },
  ];

  const initialValues = {
    invoiceID: '',
    amount: 0,
    method: 'cash',
    reference: '',
    notes: '',
  };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const method = String(values.method ?? 'cash') as Payment['method'];
      const payload = {
        invoiceID: Number(values.invoiceID),
        amount: Number(values.amount ?? 0),
        method: PAYMENT_METHOD_NUM[method],
        reference: values.reference ? String(values.reference) : null,
        notes: values.notes ? String(values.notes) : null,
      };
      await invoicesService.recordPayment(payload);
      setDialogOpen(false);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('payments.title')}</h1>
        <Button onClick={() => { setFormError(null); setDialogOpen(true); }}>
          <Plus className="w-4 h-4 mr-2" />
          {t('payments.newPayment')}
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
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.amount')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.paymentMethod')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.date')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.reference')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.map((p) => (
                  <TableRow key={p.id}>
                    <TableCell className="font-medium">{p.invoiceNumber}</TableCell>
                    <TableCell>{p.clinicName}</TableCell>
                    <TableCell className="text-green-600 font-semibold">${p.amount.toLocaleString()}</TableCell>
                    <TableCell>
                      <Badge variant="outline" className={methodColors[p.method]}>{t(`payments.methods.${p.method}`)}</Badge>
                    </TableCell>
                    <TableCell>{p.date}</TableCell>
                    <TableCell>{p.reference}</TableCell>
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
        title={t('payments.newPayment')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />
    </div>
  );
}
