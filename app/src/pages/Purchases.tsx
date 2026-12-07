import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent } from '@/components/ui/card';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { FilterBar, FilterField, filterControlClass } from '@/components/common/FilterBar';
import { Pagination, usePagination } from '@/components/common/Pagination';
import { purchasesService, suppliersService, inventoryService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { cn } from '@/lib/utils';
import type {
  PurchaseListItemDto,
  PurchasePaymentDto,
  SupplierDto,
  MaterialDto,
  CashAccountDto,
} from '@/api/types';

interface DraftLine {
  materialID: number;
  qty: number;
  unitCost: number;
}

interface PurchaseFilters {
  search: string;
  supplierId: string;
  status: string;
  from: string;
  to: string;
}

const EMPTY_FILTERS: PurchaseFilters = {
  search: '',
  supplierId: '',
  status: '',
  from: '',
  to: '',
};

const METHOD_OPTIONS = [1, 2, 3, 4, 5, 6];

const STATUS_COLORS: Record<string, string> = {
  Draft: 'bg-slate-100 text-slate-700 border-slate-200',
  Received: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Cancelled: 'bg-rose-100 text-rose-700 border-rose-200',
};

export default function Purchases() {
  const { t } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<PurchaseListItemDto[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([]);
  const [materials, setMaterials] = useState<MaterialDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const [draft, setDraft] = useState<PurchaseFilters>(EMPTY_FILTERS);
  const [filters, setFilters] = useState<PurchaseFilters>(EMPTY_FILTERS);

  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingPurchase, setEditingPurchase] = useState<PurchaseListItemDto | null>(null);
  const [editValues, setEditValues] = useState<Record<string, unknown>>({});
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [lines, setLines] = useState<DraftLine[]>([]);
  const [lineMaterial, setLineMaterial] = useState('');
  const [lineQty, setLineQty] = useState('');
  const [lineCost, setLineCost] = useState('');

  const [payingPurchase, setPayingPurchase] = useState<PurchaseListItemDto | null>(null);
  const [payments, setPayments] = useState<PurchasePaymentDto[]>([]);
  const [paymentsLoading, setPaymentsLoading] = useState(false);
  const [payAmount, setPayAmount] = useState('');
  const [payMethod, setPayMethod] = useState('1');
  const [payAccount, setPayAccount] = useState('');
  const [payDate, setPayDate] = useState(new Date().toISOString().slice(0, 10));
  const [payReference, setPayReference] = useState('');
  const [payError, setPayError] = useState<string | null>(null);
  const [deletePaymentTarget, setDeletePaymentTarget] = useState<PurchasePaymentDto | null>(null);
  const [deletingPayment, setDeletingPayment] = useState(false);

  const today = new Date().toISOString().slice(0, 10);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, sups, mats, accs] = await Promise.all([
        purchasesService.list(labId, {
          supplierId: filters.supplierId ? Number(filters.supplierId) : undefined,
          status: filters.status || undefined,
          from: filters.from || undefined,
          to: filters.to || undefined,
          search: filters.search || undefined,
          pageSize: 200,
        }),
        suppliersService.list(labId),
        inventoryService.materials(labId),
        cashService.accounts(labId, true),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setSuppliers(Array.isArray(sups) ? sups : []);
      setMaterials(Array.isArray(mats) ? mats : []);
      setAccounts(Array.isArray(accs) ? accs : []);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [labId, filters]);

  const pagination = usePagination(items, 25);

  const supplierOptions = useMemo(
    () => suppliers.filter((s) => s.isActive).map((s) => ({ value: String(s.supplierID), label: s.supplierName })),
    [suppliers],
  );

  const accountLabel = (account: CashAccountDto) =>
    `${account.name} (${t(`cash.accountTypes.${account.type.toLowerCase()}`, account.type)})`;

  const linesTotal = lines.reduce((sum, l) => sum + l.qty * l.unitCost, 0);

  const addLine = () => {
    const materialID = Number(lineMaterial);
    const qty = Number(lineQty);
    const unitCost = Number(lineCost);
    if (!materialID || qty <= 0 || unitCost < 0) return;
    if (lines.some((l) => l.materialID === materialID)) return;
    setLines((prev) => [...prev, { materialID, qty, unitCost }]);
    setLineMaterial('');
    setLineQty('');
    setLineCost('');
  };

  const fields: FieldDef[] = [
    { name: 'supplierID', label: t('purchases.supplier'), type: 'select', required: true, options: supplierOptions },
    { name: 'purchaseDate', label: t('common.date'), type: 'date', required: true },
    { name: 'dueDate', label: t('purchases.dueDate'), type: 'date' },
    { name: 'invoiceNumber', label: t('purchases.invoiceNumber') },
    { name: 'taxAmount', label: t('purchases.taxAmount'), type: 'number', min: 0, step: '0.01' },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const openEdit = async (purchase: PurchaseListItemDto) => {
    setFormError(null);
    try {
      const detail = await purchasesService.getById(purchase.purchaseID);
      setEditingPurchase(purchase);
      setEditValues({
        supplierID: String(detail.supplierID),
        purchaseDate: detail.purchaseDate.slice(0, 10),
        dueDate: detail.dueDate ? detail.dueDate.slice(0, 10) : '',
        invoiceNumber: detail.invoiceNumber ?? '',
        taxAmount: detail.taxAmount,
        notes: detail.notes ?? '',
      });
      setLines(detail.items.map((i) => ({ materialID: i.materialID, qty: i.qty, unitCost: i.unitCost })));
      setDialogOpen(true);
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  const handleCreate = async (values: Record<string, unknown>) => {
    if (lines.length === 0) {
      setFormError(t('purchases.addAtLeastOneItem'));
      return;
    }
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        supplierID: Number(values.supplierID),
        purchaseDate: String(values.purchaseDate || today),
        dueDate: values.dueDate ? String(values.dueDate) : undefined,
        invoiceNumber: values.invoiceNumber ? String(values.invoiceNumber) : undefined,
        taxAmount: Number(values.taxAmount ?? 0),
        notes: values.notes ? String(values.notes) : undefined,
        items: lines,
      };
      if (editingPurchase) {
        await purchasesService.update(editingPurchase.purchaseID, payload);
      } else {
        await purchasesService.create({ labID: labId, ...payload });
      }
      setDialogOpen(false);
      setEditingPurchase(null);
      setLines([]);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const runAction = async (action: () => Promise<unknown>) => {
    setActionError(null);
    try {
      await action();
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  const openPayments = async (purchase: PurchaseListItemDto) => {
    setPayingPurchase(purchase);
    setPayError(null);
    setPaymentsLoading(true);
    setPayAmount('');
    setPayMethod('1');
    setPayAccount(accounts[0] ? String(accounts[0].cashAccountID) : '');
    setPayDate(today);
    setPayReference('');
    try {
      const list = await purchasesService.payments(purchase.purchaseID);
      setPayments(Array.isArray(list) ? list : []);
    } catch (err) {
      setPayError(getErrorMessage(err));
    } finally {
      setPaymentsLoading(false);
    }
  };

  const addPayment = async () => {
    if (!payingPurchase) return;
    setPayError(null);
    try {
      await purchasesService.addPayment(payingPurchase.purchaseID, {
        amount: Number(payAmount),
        method: Number(payMethod),
        reference: payReference || undefined,
        cashAccountID: Number(payAccount),
        paymentDate: payDate,
      });
      const list = await purchasesService.payments(payingPurchase.purchaseID);
      setPayments(Array.isArray(list) ? list : []);
      setPayAmount('');
      setPayReference('');
      await load();
    } catch (err) {
      setPayError(getErrorMessage(err));
    }
  };

  const deletePayment = async () => {
    if (!payingPurchase || !deletePaymentTarget) return;
    setDeletingPayment(true);
    setPayError(null);
    try {
      await purchasesService.deletePayment(payingPurchase.purchaseID, deletePaymentTarget.purchasePaymentID);
      setDeletePaymentTarget(null);
      const list = await purchasesService.payments(payingPurchase.purchaseID);
      setPayments(Array.isArray(list) ? list : []);
      await load();
    } catch (err) {
      setPayError(getErrorMessage(err));
      setDeletePaymentTarget(null);
    } finally {
      setDeletingPayment(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.purchases')}</h1>
        <Button onClick={() => { setEditingPurchase(null); setLines([]); setDialogOpen(true); }}>
          {t('purchases.newPurchase')}
        </Button>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <FilterBar
        actions={
          <>
            <Button variant="outline" onClick={() => { setDraft(EMPTY_FILTERS); setFilters(EMPTY_FILTERS); }}>
              {t('common.resetFilters')}
            </Button>
            <Button onClick={() => setFilters({ ...draft })}>{t('common.applyFilters')}</Button>
          </>
        }
      >
        <FilterField label={t('common.search')} htmlFor="purchase-search">
          <input
            id="purchase-search"
            type="search"
            value={draft.search}
            onChange={(e) => setDraft({ ...draft, search: e.target.value })}
            onKeyDown={(e) => { if (e.key === 'Enter') setFilters({ ...draft }); }}
            placeholder={t('purchases.searchPlaceholder')}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
        <FilterField label={t('purchases.filters.supplier')} htmlFor="purchase-supplier">
          <select
            id="purchase-supplier"
            value={draft.supplierId}
            onChange={(e) => setDraft({ ...draft, supplierId: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('purchases.filters.allSuppliers')}</option>
            {supplierOptions.map((option) => (
              <option key={option.value} value={option.value}>{option.label}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.status')} htmlFor="purchase-status">
          <select
            id="purchase-status"
            value={draft.status}
            onChange={(e) => setDraft({ ...draft, status: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('purchases.filters.allStatuses')}</option>
            {['Draft', 'Received', 'Cancelled'].map((status) => (
              <option key={status} value={status}>{t(`purchases.statuses.${status}`)}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.fromDate')} htmlFor="purchase-from">
          <input
            id="purchase-from"
            type="date"
            value={draft.from}
            onChange={(e) => setDraft({ ...draft, from: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
        <FilterField label={t('common.toDate')} htmlFor="purchase-to">
          <input
            id="purchase-to"
            type="date"
            value={draft.to}
            onChange={(e) => setDraft({ ...draft, to: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
      </FilterBar>

      <Card>
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t('purchases.number')}</TableHead>
                <TableHead>{t('purchases.supplier')}</TableHead>
                <TableHead>{t('common.date')}</TableHead>
                <TableHead className="text-end">{t('purchases.total')}</TableHead>
                <TableHead className="text-end">{t('purchases.paid')}</TableHead>
                <TableHead className="text-end">{t('purchases.balance')}</TableHead>
                <TableHead>{t('common.status')}</TableHead>
                <TableHead>{t('common.actions')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {loading ? (
                <TableRow><TableCell colSpan={8} className="p-4">{t('common.loading')}</TableCell></TableRow>
              ) : pagination.total === 0 ? (
                <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noFilterResults')}</TableCell></TableRow>
              ) : pagination.paged.map((p) => (
                <TableRow key={p.purchaseID}>
                  <TableCell className="font-mono">{p.purchaseNumber}</TableCell>
                  <TableCell>{p.supplierName}</TableCell>
                  <TableCell className="tabular-nums">{date(p.purchaseDate)}</TableCell>
                  <TableCell className="text-end tabular-nums">{money(p.totalAmount)}</TableCell>
                  <TableCell className="text-end tabular-nums">{money(p.amountPaid)}</TableCell>
                  <TableCell className="text-end font-medium tabular-nums">{money(p.balance)}</TableCell>
                  <TableCell>
                    <Badge variant="outline" className={STATUS_COLORS[p.status] ?? ''}>
                      {t(`purchases.statuses.${p.status}`, p.status)}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <div className="flex flex-wrap gap-1">
                      {p.status === 'Draft' && (
                        <>
                          <Button size="sm" variant="ghost" onClick={() => void openEdit(p)}>
                            {t('common.edit')}
                          </Button>
                          <Button size="sm" onClick={() => void runAction(() => purchasesService.receive(p.purchaseID))}>
                            {t('purchases.receive')}
                          </Button>
                          <Button size="sm" variant="outline" onClick={() => void runAction(() => purchasesService.delete(p.purchaseID))}>
                            {t('common.delete')}
                          </Button>
                        </>
                      )}
                      {p.status === 'Received' && p.balance > 0 && (
                        <Button size="sm" onClick={() => void openPayments(p)}>
                          {t('purchases.pay')}
                        </Button>
                      )}
                      {p.status !== 'Cancelled' && (
                        <Button size="sm" variant="outline" onClick={() => void runAction(() => purchasesService.cancel(p.purchaseID))}>
                          {t('common.cancel')}
                        </Button>
                      )}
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

      {/* Create / edit purchase dialog */}
      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={(open) => {
          setDialogOpen(open);
          if (!open) {
            setEditingPurchase(null);
            setLines([]);
          }
        }}
        title={editingPurchase ? t('purchases.editPurchase') : t('purchases.newPurchase')}
        fields={fields}
        initialValues={editingPurchase ? editValues : { purchaseDate: today, taxAmount: 0 }}
        onSubmit={handleCreate}
        submitting={submitting}
        error={formError}
      >
        <div className="space-y-3 rounded-md border p-3">
          <p className="text-sm font-medium">{t('purchases.items')}</p>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-4">
            <select
              value={lineMaterial}
              onChange={(e) => setLineMaterial(e.target.value)}
              className={filterControlClass}
            >
              <option value="">{t('purchases.material')}</option>
              {materials.map((m) => (
                <option key={m.materialID} value={m.materialID}>{m.materialName}</option>
              ))}
            </select>
            <input
              type="number"
              min="0"
              step="0.001"
              placeholder={t('purchases.qty')}
              value={lineQty}
              onChange={(e) => setLineQty(e.target.value)}
              className={filterControlClass}
            />
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('purchases.unitCost')}
              value={lineCost}
              onChange={(e) => setLineCost(e.target.value)}
              className={filterControlClass}
            />
            <Button type="button" variant="outline" onClick={addLine}>{t('common.add')}</Button>
          </div>
          {lines.length > 0 && (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('purchases.material')}</TableHead>
                  <TableHead>{t('purchases.qty')}</TableHead>
                  <TableHead>{t('purchases.unitCost')}</TableHead>
                  <TableHead>{t('purchases.lineTotal')}</TableHead>
                  <TableHead />
                </TableRow>
              </TableHeader>
              <TableBody>
                {lines.map((l) => {
                  const material = materials.find((m) => m.materialID === l.materialID);
                  return (
                    <TableRow key={l.materialID}>
                      <TableCell>{material?.materialName ?? l.materialID}</TableCell>
                      <TableCell className="tabular-nums">{l.qty}</TableCell>
                      <TableCell className="tabular-nums">{money(l.unitCost)}</TableCell>
                      <TableCell className="tabular-nums">{money(l.qty * l.unitCost)}</TableCell>
                      <TableCell className="text-end">
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          onClick={() => setLines((prev) => prev.filter((x) => x.materialID !== l.materialID))}
                        >
                          {t('common.delete')}
                        </Button>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          )}
          <p className="text-sm">{t('purchases.subtotal')}: <strong className="tabular-nums">{money(linesTotal)}</strong></p>
        </div>
      </EntityFormDialog>

      {/* Payments dialog */}
      <EntityFormDialog
        open={payingPurchase !== null}
        onOpenChange={(open) => { if (!open) setPayingPurchase(null); }}
        title={`${t('purchases.payments')} - ${payingPurchase?.purchaseNumber ?? ''}`}
        fields={[]}
        initialValues={{}}
        onSubmit={() => { void addPayment(); }}
        submitting={false}
        error={payError}
        submitLabel={t('purchases.addPayment')}
      >
        <div className="space-y-3">
          <p className="text-sm text-muted-foreground">
            {t('purchases.balance')}: <strong className="tabular-nums">{money(payingPurchase?.balance ?? 0)}</strong>
          </p>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('common.amount')}
              value={payAmount}
              onChange={(e) => setPayAmount(e.target.value)}
              className={filterControlClass}
            />
            <select
              value={payMethod}
              onChange={(e) => setPayMethod(e.target.value)}
              className={filterControlClass}
            >
              {METHOD_OPTIONS.map((m) => (
                <option key={m} value={m}>{t(`purchases.methods.${m}`)}</option>
              ))}
            </select>
            <select
              value={payAccount}
              onChange={(e) => setPayAccount(e.target.value)}
              className={filterControlClass}
            >
              <option value="">{t('cash.account')}</option>
              {accounts.map((a) => (
                <option key={a.cashAccountID} value={a.cashAccountID}>{accountLabel(a)}</option>
              ))}
            </select>
            <input
              type="date"
              value={payDate}
              onChange={(e) => setPayDate(e.target.value)}
              className={filterControlClass}
            />
            <input
              type="text"
              placeholder={t('common.reference')}
              value={payReference}
              onChange={(e) => setPayReference(e.target.value)}
              className={cn(filterControlClass, 'sm:col-span-2')}
            />
          </div>
          <div className="rounded-md border">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('common.date')}</TableHead>
                  <TableHead>{t('common.amount')}</TableHead>
                  <TableHead>{t('cash.account')}</TableHead>
                  <TableHead>{t('common.reference')}</TableHead>
                  <TableHead>{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {paymentsLoading ? (
                  <TableRow><TableCell colSpan={5} className="p-2">{t('common.loading')}</TableCell></TableRow>
                ) : payments.length === 0 ? (
                  <TableRow><TableCell colSpan={5} className="p-2 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                ) : payments.map((p) => (
                  <TableRow key={p.purchasePaymentID}>
                    <TableCell className="tabular-nums">{date(p.paymentDate)}</TableCell>
                    <TableCell className="tabular-nums">{money(p.amount)}</TableCell>
                    <TableCell>{p.cashAccountName}</TableCell>
                    <TableCell>{p.reference || '—'}</TableCell>
                    <TableCell>
                      <Button size="sm" variant="ghost" className="text-destructive" onClick={() => setDeletePaymentTarget(p)}>
                        {t('common.delete')}
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        </div>
      </EntityFormDialog>

      <ConfirmDialog
        open={Boolean(deletePaymentTarget)}
        onOpenChange={(open) => !open && setDeletePaymentTarget(null)}
        title={t('purchases.deletePayment')}
        description={t('purchases.deletePaymentConfirm', { amount: deletePaymentTarget?.amount ?? 0 })}
        loading={deletingPayment}
        onConfirm={deletePayment}
      />
    </div>
  );
}
