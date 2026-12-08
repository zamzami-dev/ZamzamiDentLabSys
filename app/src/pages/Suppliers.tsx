import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { cn } from '@/lib/utils';
import { Plus, Search, Truck } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { suppliersService } from '@/api/services';
import type { SupplierDto, SupplierStatementDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { localizedText } from '@/api/mappers';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { FilterBar, FilterField, filterControlClass } from '@/components/common/FilterBar';
import { Pagination, usePagination } from '@/components/common/Pagination';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Suppliers() {
  const { t, i18n } = useTranslation();
  const { money, number, date } = useFormat();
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

  const term = search.trim().toLowerCase();
  const filtered = suppliers.filter(
    (s) =>
      term === '' ||
      s.supplierName.toLowerCase().includes(term) ||
      (s.supplierNameAr ?? '').toLowerCase().includes(term) ||
      (s.contactPerson ?? '').toLowerCase().includes(term) ||
      (s.phone ?? '').toLowerCase().includes(term) ||
      (s.email ?? '').toLowerCase().includes(term),
  );

  const pagination = usePagination(filtered, 25);

  const fields: FieldDef[] = [
    { name: 'supplierName', label: t('suppliers.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'supplierNameAr', label: t('suppliers.nameAr'), type: 'text', maxLength: 150 },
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
        supplierNameAr: editing.supplierNameAr ?? '',
        contactPerson: editing.contactPerson ?? '',
        phone: editing.phone ?? '',
        email: editing.email ?? '',
        address: editing.address ?? '',
        isActive: editing.isActive,
      }
    : {
        supplierName: '',
        supplierNameAr: '',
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
        supplierNameAr: values.supplierNameAr ? String(values.supplierNameAr) : null,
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
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('suppliers.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="me-2 h-4 w-4" />
          {t('suppliers.newSupplier')}
        </Button>
      </div>

      <FilterBar
        actions={
          <Button variant="outline" onClick={() => setSearch('')}>
            {t('common.resetFilters')}
          </Button>
        }
      >
        <FilterField label={t('common.search')} htmlFor="supplier-search">
          <div className="relative">
            <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
            <input
              id="supplier-search"
              type="search"
              placeholder={t('suppliers.searchPlaceholder')}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className={cn(filterControlClass, 'w-full ps-9')}
            />
          </div>
        </FilterField>
      </FilterBar>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && filtered.length === 0 && <EmptyState />}

      {!loading && !error && filtered.length > 0 && (
        <>
          <Card>
            <CardContent className="p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('suppliers.name')}</TableHead>
                    <TableHead>{t('suppliers.contactPerson')}</TableHead>
                    <TableHead>{t('suppliers.phone')}</TableHead>
                    <TableHead>{t('suppliers.email')}</TableHead>
                    <TableHead className="text-end">{t('suppliers.materialCount')}</TableHead>
                    <TableHead className="text-end">{t('suppliers.balance')}</TableHead>
                    <TableHead>{t('suppliers.status')}</TableHead>
                    <TableHead>{t('common.actions')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {pagination.paged.map((s) => (
                    <TableRow key={s.supplierID}>
                      <TableCell>
                        <div className="flex items-center gap-2">
                          <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10">
                            <Truck className="h-4 w-4 text-primary" />
                          </div>
                          <div>
                            <p className="font-medium">{localizedText(i18n.language, s.supplierName, s.supplierNameAr)}</p>
                            {s.address && <p className="text-xs text-muted-foreground">{s.address}</p>}
                          </div>
                        </div>
                      </TableCell>
                      <TableCell>{s.contactPerson || '—'}</TableCell>
                      <TableCell dir="ltr">{s.phone || '—'}</TableCell>
                      <TableCell dir="ltr">{s.email || '—'}</TableCell>
                      <TableCell className="text-end tabular-nums">{number(s.materialCount)}</TableCell>
                      <TableCell className={cn(
                        'text-end tabular-nums',
                        s.balance > 0 && 'font-medium text-amber-600',
                      )}>
                        {money(s.balance)}
                      </TableCell>
                      <TableCell>
                        <Badge variant={s.isActive ? 'default' : 'secondary'}>
                          {s.isActive ? t('common.active') : t('common.inactive')}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        <div className="flex flex-wrap items-center gap-1">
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

          <Pagination
            page={pagination.page}
            totalPages={pagination.totalPages}
            total={pagination.total}
            pageSize={pagination.pageSize}
            onPageChange={pagination.setPage}
            onPageSizeChange={pagination.setPageSize}
          />
        </>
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
        <DialogContent className="sm:max-w-3xl max-h-[90vh] overflow-y-auto">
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
                  <p className="text-lg font-semibold tabular-nums">{money(statement.totalPurchases)}</p>
                </div>
                <div className="rounded-lg border p-3">
                  <p className="text-xs text-muted-foreground">{t('suppliers.totalPaid')}</p>
                  <p className="text-lg font-semibold tabular-nums">{money(statement.totalPaid)}</p>
                </div>
                <div className="rounded-lg border p-3">
                  <p className="text-xs text-muted-foreground">{t('suppliers.balance')}</p>
                  <p className={cn('text-lg font-semibold tabular-nums', statement.balance > 0 && 'text-amber-600')}>
                    {money(statement.balance)}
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
                        <TableHead className="text-end">{t('purchases.total')}</TableHead>
                        <TableHead className="text-end">{t('purchases.paid')}</TableHead>
                        <TableHead className="text-end">{t('purchases.balance')}</TableHead>
                        <TableHead>{t('common.status')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {statement.purchases.map((line) => (
                        <TableRow key={line.purchaseID}>
                          <TableCell className="font-mono">{line.purchaseNumber}</TableCell>
                          <TableCell className="tabular-nums">{date(line.purchaseDate)}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(line.totalAmount)}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(line.amountPaid)}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(line.balance)}</TableCell>
                          <TableCell>{t(`purchases.statuses.${line.status}`, line.status)}</TableCell>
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
                        <TableHead className="text-end">{t('common.amount')}</TableHead>
                        <TableHead>{t('cash.account')}</TableHead>
                        <TableHead>{t('common.reference')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {statement.payments.map((payment) => (
                        <TableRow key={payment.purchasePaymentID}>
                          <TableCell className="tabular-nums">{date(payment.paymentDate)}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(payment.amount)}</TableCell>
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
