import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { purchasesService, suppliersService, inventoryService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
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

const METHOD_OPTIONS = [1, 2, 3, 4, 5, 6];

export default function Purchases() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<PurchaseListItemDto[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([]);
  const [materials, setMaterials] = useState<MaterialDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState('');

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
        purchasesService.list(labId, { status: statusFilter || undefined, pageSize: 100 }),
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
  }, [labId, statusFilter]);

  const supplierOptions = useMemo(
    () => suppliers.filter((s) => s.isActive).map((s) => ({ value: String(s.supplierID), label: s.supplierName })),
    [suppliers],
  );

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
        <div className="flex items-center gap-2">
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          >
            <option value="">{t('common.status')}: {t('common.all')}</option>
            <option value="Draft">{t('purchases.statusDraft')}</option>
            <option value="Received">{t('purchases.statusReceived')}</option>
            <option value="Cancelled">{t('purchases.statusCancelled')}</option>
          </select>
          <Button onClick={() => { setLines([]); setDialogOpen(true); }}>{t('common.add')}</Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('purchases.number')}</th>
              <th className="p-3 text-start">{t('purchases.supplier')}</th>
              <th className="p-3 text-start">{t('common.date')}</th>
              <th className="p-3 text-start">{t('purchases.total')}</th>
              <th className="p-3 text-start">{t('purchases.paid')}</th>
              <th className="p-3 text-start">{t('purchases.balance')}</th>
              <th className="p-3 text-start">{t('common.status')}</th>
              <th className="p-3 text-start">{t('common.actions')}</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td className="p-4" colSpan={8}>{t('common.loading')}</td></tr>
            ) : items.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
            ) : items.map((p) => (
              <tr key={p.purchaseID} className="border-b last:border-0">
                <td className="p-3 font-mono">{p.purchaseNumber}</td>
                <td className="p-3">{p.supplierName}</td>
                <td className="p-3">{p.purchaseDate}</td>
                <td className="p-3">{p.totalAmount}</td>
                <td className="p-3">{p.amountPaid}</td>
                <td className="p-3">{p.balance}</td>
                <td className="p-3">{p.status}</td>
                <td className="p-3">
                  <div className="flex flex-wrap gap-2">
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
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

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
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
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
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('purchases.unitCost')}
              value={lineCost}
              onChange={(e) => setLineCost(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <Button type="button" variant="outline" onClick={addLine}>{t('common.add')}</Button>
          </div>
          {lines.length > 0 && (
            <table className="w-full text-xs">
              <thead>
                <tr className="border-b">
                  <th className="p-1 text-start">{t('purchases.material')}</th>
                  <th className="p-1 text-start">{t('purchases.qty')}</th>
                  <th className="p-1 text-start">{t('purchases.unitCost')}</th>
                  <th className="p-1 text-start">{t('purchases.lineTotal')}</th>
                  <th className="p-1" />
                </tr>
              </thead>
              <tbody>
                {lines.map((l) => {
                  const material = materials.find((m) => m.materialID === l.materialID);
                  return (
                    <tr key={l.materialID} className="border-b last:border-0">
                      <td className="p-1">{material?.materialName ?? l.materialID}</td>
                      <td className="p-1">{l.qty}</td>
                      <td className="p-1">{l.unitCost}</td>
                      <td className="p-1">{(l.qty * l.unitCost).toFixed(2)}</td>
                      <td className="p-1 text-end">
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          onClick={() => setLines((prev) => prev.filter((x) => x.materialID !== l.materialID))}
                        >
                          {t('common.delete')}
                        </Button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          )}
          <p className="text-sm">{t('purchases.subtotal')}: <strong>{linesTotal.toFixed(2)}</strong></p>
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
            {t('purchases.balance')}: <strong>{payingPurchase?.balance ?? 0}</strong>
          </p>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('common.amount')}
              value={payAmount}
              onChange={(e) => setPayAmount(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <select
              value={payMethod}
              onChange={(e) => setPayMethod(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            >
              {METHOD_OPTIONS.map((m) => (
                <option key={m} value={m}>{t(`purchases.methods.${m}`)}</option>
              ))}
            </select>
            <select
              value={payAccount}
              onChange={(e) => setPayAccount(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            >
              <option value="">{t('cash.account')}</option>
              {accounts.map((a) => (
                <option key={a.cashAccountID} value={a.cashAccountID}>{a.name} ({a.type})</option>
              ))}
            </select>
            <input
              type="date"
              value={payDate}
              onChange={(e) => setPayDate(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <input
              type="text"
              placeholder={t('common.reference')}
              value={payReference}
              onChange={(e) => setPayReference(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm sm:col-span-2"
            />
          </div>
          <div className="rounded-md border">
            <table className="w-full text-xs">
              <thead className="border-b bg-muted/50">
                <tr>
                  <th className="p-2 text-start">{t('common.date')}</th>
                  <th className="p-2 text-start">{t('common.amount')}</th>
                  <th className="p-2 text-start">{t('cash.account')}</th>
                  <th className="p-2 text-start">{t('common.reference')}</th>
                  <th className="p-2 text-start">{t('common.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {paymentsLoading ? (
                  <tr><td className="p-2" colSpan={5}>{t('common.loading')}</td></tr>
                ) : payments.length === 0 ? (
                  <tr><td className="p-2 text-muted-foreground" colSpan={5}>{t('common.noData')}</td></tr>
                ) : payments.map((p) => (
                  <tr key={p.purchasePaymentID} className="border-b last:border-0">
                    <td className="p-2">{p.paymentDate}</td>
                    <td className="p-2">{p.amount}</td>
                    <td className="p-2">{p.cashAccountName}</td>
                    <td className="p-2">{p.reference || '-'}</td>
                    <td className="p-2">
                      <Button size="sm" variant="ghost" className="text-destructive" onClick={() => setDeletePaymentTarget(p)}>
                        {t('common.delete')}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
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
