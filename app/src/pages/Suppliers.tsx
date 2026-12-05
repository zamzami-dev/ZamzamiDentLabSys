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
import { Plus, Search, Truck } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { suppliersService } from '@/api/services';
import type { SupplierDto, SupplierStatementDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Suppliers() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<SupplierDto[]>(
    async () => await suppliersService.list(labId),
    [labId],
  );

  const suppliers = data ?? [];

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<SupplierDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<SupplierDto | null>(null);
  const [deleting, setDeleting] = useState(false);

  const [statementTarget, setStatementTarget] = useState<SupplierDto | null>(null);
  const [statement, setStatement] = useState<SupplierStatementDto | null>(null);
  const [statementLoading, setStatementLoading] = useState(false);
  const [statementError, setStatementError] = useState<string | null>(null);

  const filtered = suppliers.filter(
    (s) =>
      search === '' ||
      s.supplierName.toLowerCase().includes(search.toLowerCase()) ||
      (s.contactPerson ?? '').toLowerCase().includes(search.toLowerCase()) ||
      (s.phone ?? '').toLowerCase().includes(search.toLowerCase()) ||
      (s.email ?? '').toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'supplierName', label: t('suppliers.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'contactPerson', label: t('suppliers.contactPerson'), type: 'text', maxLength: 150 },
    { name: 'phone', label: t('suppliers.phone'), type: 'text', phone: true },
    { name: 'email', label: t('suppliers.email'), type: 'text', email: true },
    { name: 'address', label: t('suppliers.address'), type: 'text', maxLength: 300 },
    { name: 'isActive', label: t('suppliers.status'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (supplier: SupplierDto) => { setEditing(supplier); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        supplierName: editing.supplierName,
        contactPerson: editing.contactPerson ?? '',
        phone: editing.phone ?? '',
        email: editing.email ?? '',
        address: editing.address ?? '',
        isActive: editing.isActive,
      }
    : {
        supplierName: '',
        contactPerson: '',
        phone: '',
        email: '',
        address: '',
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        supplierName: String(values.supplierName ?? ''),
        contactPerson: values.contactPerson ? String(values.contactPerson) : null,
        phone: values.phone ? String(values.phone) : null,
        email: values.email ? String(values.email) : null,
        address: values.address ? String(values.address) : null,
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await suppliersService.update(editing.supplierID, payload);
      } else {
        await suppliersService.create(payload);
      }
      setDialogOpen(false);
      await reload();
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
      await suppliersService.delete(deleteTarget.supplierID);
      setDeleteTarget(null);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setDeleting(false);
    }
  };

  const openStatement = async (supplier: SupplierDto) => {
    setStatementTarget(supplier);
    setStatement(null);
    setStatementError(null);
    setStatementLoading(true);
    try {
      setStatement(await suppliersService.statement(supplier.supplierID));
    } catch (err) {
      setStatementError(getErrorMessage(err));
    } finally {
      setStatementLoading(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('suppliers.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('suppliers.newSupplier')}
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
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.name')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.contactPerson')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.phone')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.email')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.materialCount')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.balance')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('suppliers.status')}</TableHead>
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.map((s) => (
                  <TableRow key={s.supplierID}>
                    <TableCell>
                      <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                        <div className="w-8 h-8 rounded-lg bg-primary/10 flex items-center justify-center">
                          <Truck className="w-4 h-4 text-primary" />
                        </div>
                        <div className={isRTL ? 'text-right' : ''}>
                          <p className="font-medium">{s.supplierName}</p>
                          {s.address && <p className="text-xs text-muted-foreground">{s.address}</p>}
                        </div>
                      </div>
                    </TableCell>
                    <TableCell>{s.contactPerson || '—'}</TableCell>
                    <TableCell dir="ltr">{s.phone || '—'}</TableCell>
                    <TableCell dir="ltr">{s.email || '—'}</TableCell>
                    <TableCell>{s.materialCount}</TableCell>
                    <TableCell className={s.balance > 0 ? 'font-medium text-amber-600' : ''}>
                      ${s.balance.toLocaleString()}
                    </TableCell>
                    <TableCell>
                      <Badge variant={s.isActive ? 'default' : 'secondary'}>
                        {s.isActive ? t('common.active') : t('common.inactive')}
                      </Badge>
                    </TableCell>
                    <TableCell>
                      <div className={cn('flex items-center gap-1', isRTL && 'flex-row-reverse')}>
                        <Button variant="ghost" size="sm" onClick={() => void openStatement(s)}>{t('suppliers.statement')}</Button>
                        <Button variant="ghost" size="sm" onClick={() => openEdit(s)}>{t('common.edit')}</Button>
                        <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setDeleteTarget(s)}>{t('common.delete')}</Button>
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
        title={editing ? t('suppliers.editSupplier') : t('suppliers.newSupplier')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />

      <Dialog open={Boolean(statementTarget)} onOpenChange={(open) => { if (!open) { setStatementTarget(null); setStatement(null); } }}>
        <DialogContent className="max-w-3xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>
              {t('suppliers.statementTitle')} — {statementTarget?.supplierName ?? ''}
            </DialogTitle>
          </DialogHeader>

          {statementLoading && <LoadingState />}
          {statementError && <ErrorState message={statementError} />}

          {!statementLoading && !statementError && statement && (
            <div className="space-y-5">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                <div className="rounded-lg border p-3">
                  <p className="text-xs text-muted-foreground">{t('suppliers.totalPurchases')}</p>
                  <p className="text-lg font-semibold">${statement.totalPurchases.toLocaleString()}</p>
                </div>
                <div className="rounded-lg border p-3">
                  <p className="text-xs text-muted-foreground">{t('suppliers.totalPaid')}</p>
                  <p className="text-lg font-semibold">${statement.totalPaid.toLocaleString()}</p>
                </div>
                <div className="rounded-lg border p-3">
                  <p className="text-xs text-muted-foreground">{t('suppliers.balance')}</p>
                  <p className={cn('text-lg font-semibold', statement.balance > 0 && 'text-amber-600')}>
                    ${statement.balance.toLocaleString()}
                  </p>
                </div>
              </div>

              <div>
                <h3 className="mb-2 font-medium">{t('suppliers.purchases')}</h3>
                {statement.purchases.length === 0 ? (
                  <p className="text-sm text-muted-foreground">{t('common.noData')}</p>
                ) : (
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('purchases.number')}</TableHead>
                        <TableHead>{t('common.date')}</TableHead>
                        <TableHead>{t('purchases.total')}</TableHead>
                        <TableHead>{t('purchases.paid')}</TableHead>
                        <TableHead>{t('purchases.balance')}</TableHead>
                        <TableHead>{t('common.status')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {statement.purchases.map((line) => (
                        <TableRow key={line.purchaseID}>
                          <TableCell className="font-mono">{line.purchaseNumber}</TableCell>
                          <TableCell>{line.purchaseDate}</TableCell>
                          <TableCell>{line.totalAmount.toLocaleString()}</TableCell>
                          <TableCell>{line.amountPaid.toLocaleString()}</TableCell>
                          <TableCell>{line.balance.toLocaleString()}</TableCell>
                          <TableCell>{line.status}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                )}
              </div>

              <div>
                <h3 className="mb-2 font-medium">{t('purchases.payments')}</h3>
                {statement.payments.length === 0 ? (
                  <p className="text-sm text-muted-foreground">{t('common.noData')}</p>
                ) : (
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('common.date')}</TableHead>
                        <TableHead>{t('common.amount')}</TableHead>
                        <TableHead>{t('cash.account')}</TableHead>
                        <TableHead>{t('common.reference')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {statement.payments.map((payment) => (
                        <TableRow key={payment.purchasePaymentID}>
                          <TableCell>{payment.paymentDate}</TableCell>
                          <TableCell>{payment.amount.toLocaleString()}</TableCell>
                          <TableCell>{payment.cashAccountName}</TableCell>
                          <TableCell>{payment.reference || '—'}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                )}
              </div>
            </div>
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: deleteTarget?.supplierName ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}
