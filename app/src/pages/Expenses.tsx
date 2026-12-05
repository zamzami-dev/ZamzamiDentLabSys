import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { expensesService, cashService, suppliersService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type { ExpenseDto, ExpenseCategoryDto, CashAccountDto, SupplierDto } from '@/api/types';
import { cn } from '@/lib/utils';

const CATEGORY_TYPES = [
  { value: '1', key: 'Rent' },
  { value: '2', key: 'Utilities' },
  { value: '3', key: 'Supplies' },
  { value: '4', key: 'Travel' },
  { value: '5', key: 'Equipment' },
  { value: '6', key: 'Other' },
];

export default function Expenses() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<ExpenseDto[]>([]);
  const [categories, setCategories] = useState<ExpenseCategoryDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<'expenses' | 'categories'>('expenses');

  // Expense dialog
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingExpense, setEditingExpense] = useState<ExpenseDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [cancelTarget, setCancelTarget] = useState<ExpenseDto | null>(null);
  const [cancelling, setCancelling] = useState(false);

  // Category dialog
  const [categoryDialogOpen, setCategoryDialogOpen] = useState(false);
  const [editingCategory, setEditingCategory] = useState<ExpenseCategoryDto | null>(null);
  const [categorySubmitting, setCategorySubmitting] = useState(false);
  const [categoryError, setCategoryError] = useState<string | null>(null);
  const [deleteCategoryTarget, setDeleteCategoryTarget] = useState<ExpenseCategoryDto | null>(null);
  const [deletingCategory, setDeletingCategory] = useState(false);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, cats, accs, sups] = await Promise.all([
        expensesService.list(labId, { pageSize: 200 }),
        expensesService.categories(labId),
        cashService.accounts(labId, true),
        suppliersService.list(labId, undefined, true),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setCategories(Array.isArray(cats) ? cats : []);
      setAccounts(Array.isArray(accs) ? accs : []);
      setSuppliers(Array.isArray(sups) ? sups : []);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [labId]);

  const categoryOptions = useMemo(
    () => categories.filter((c) => c.isActive).map((c) => ({ value: String(c.expenseCategoryID), label: c.name })),
    [categories],
  );

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  const supplierOptions = useMemo(
    () => suppliers.map((s) => ({ value: String(s.supplierID), label: s.supplierName })),
    [suppliers],
  );

  const categoryTypeOptions = useMemo(
    () => CATEGORY_TYPES.map((c) => ({ value: c.value, label: t(`expenses.categoryTypes.${c.key}`) })),
    [t],
  );

  const today = new Date().toISOString().slice(0, 10);

  const createFields: FieldDef[] = [
    { name: 'reference', label: t('common.reference'), required: true },
    { name: 'amount', label: t('common.amount'), type: 'number', required: true, min: 0.01, step: '0.01' },
    { name: 'expenseCategoryID', label: t('common.category'), type: 'select', required: true, options: categoryOptions },
    { name: 'cashAccountID', label: t('cash.account'), type: 'select', required: true, options: accountOptions },
    { name: 'supplierID', label: t('purchases.supplier'), type: 'select', options: supplierOptions },
    { name: 'expenseDate', label: t('common.date'), type: 'date', required: true },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const editFields: FieldDef[] = [
    { name: 'reference', label: t('common.reference'), required: true },
    { name: 'supplierID', label: t('purchases.supplier'), type: 'select', options: supplierOptions },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const categoryFields: FieldDef[] = [
    { name: 'name', label: t('expenses.categoryName'), required: true, minLength: 2, maxLength: 100 },
    { name: 'type', label: t('common.type'), type: 'select', required: true, options: categoryTypeOptions },
    { name: 'defaultAmount', label: t('expenses.defaultAmount'), type: 'number', min: 0, step: '0.01' },
    { name: 'isActive', label: t('common.active'), type: 'checkbox' },
  ];

  const openCreate = () => {
    setEditingExpense(null);
    setFormError(null);
    setDialogOpen(true);
  };

  const openEdit = (expense: ExpenseDto) => {
    setEditingExpense(expense);
    setFormError(null);
    setDialogOpen(true);
  };

  const submitExpense = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      if (editingExpense) {
        await expensesService.update(editingExpense.expenseID, {
          labID: labId,
          reference: String(values.reference ?? ''),
          amount: editingExpense.amount,
          expenseCategoryID: editingExpense.expenseCategoryID,
          cashAccountID: editingExpense.cashAccountID,
          supplierID: values.supplierID ? Number(values.supplierID) : undefined,
          notes: values.notes ? String(values.notes) : undefined,
          expenseDate: editingExpense.date,
        });
      } else {
        await expensesService.create({
          reference: String(values.reference),
          amount: Number(values.amount),
          expenseCategoryID: Number(values.expenseCategoryID),
          cashAccountID: Number(values.cashAccountID),
          supplierID: values.supplierID ? Number(values.supplierID) : undefined,
          expenseDate: String(values.expenseDate || today),
          notes: values.notes ? String(values.notes) : undefined,
          labId,
        });
      }
      setDialogOpen(false);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const cancelExpense = async () => {
    if (!cancelTarget) return;
    setCancelling(true);
    setActionError(null);
    try {
      await expensesService.cancel(cancelTarget.expenseID);
      setCancelTarget(null);
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
      setCancelTarget(null);
    } finally {
      setCancelling(false);
    }
  };

  const openCreateCategory = () => {
    setEditingCategory(null);
    setCategoryError(null);
    setCategoryDialogOpen(true);
  };

  const openEditCategory = (category: ExpenseCategoryDto) => {
    setEditingCategory(category);
    setCategoryError(null);
    setCategoryDialogOpen(true);
  };

  const submitCategory = async (values: Record<string, unknown>) => {
    setCategorySubmitting(true);
    setCategoryError(null);
    try {
      const payload = {
        name: String(values.name ?? ''),
        type: Number(values.type ?? 6),
        defaultAmount: Number(values.defaultAmount ?? 0),
        isActive: Boolean(values.isActive),
      };
      if (editingCategory) {
        await expensesService.updateCategory(editingCategory.expenseCategoryID, payload);
      } else {
        await expensesService.createCategory(payload);
      }
      setCategoryDialogOpen(false);
      await load();
    } catch (err) {
      setCategoryError(getErrorMessage(err));
    } finally {
      setCategorySubmitting(false);
    }
  };

  const removeCategory = async () => {
    if (!deleteCategoryTarget) return;
    setDeletingCategory(true);
    setCategoryError(null);
    try {
      await expensesService.deleteCategory(deleteCategoryTarget.expenseCategoryID);
      setDeleteCategoryTarget(null);
      await load();
    } catch (err) {
      setCategoryError(getErrorMessage(err));
      setDeleteCategoryTarget(null);
    } finally {
      setDeletingCategory(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.expenses')}</h1>
        <Button onClick={activeTab === 'expenses' ? openCreate : openCreateCategory}>
          {activeTab === 'expenses' ? t('expenses.newExpense') : t('expenses.newCategory')}
        </Button>
      </div>

      <div className="flex gap-3 border-b">
        <button
          onClick={() => setActiveTab('expenses')}
          className={cn('border-b-2 pb-2 px-1', activeTab === 'expenses' ? 'border-primary font-medium' : 'border-transparent text-muted-foreground')}
        >
          {t('nav.expenses')}
        </button>
        <button
          onClick={() => setActiveTab('categories')}
          className={cn('border-b-2 pb-2 px-1', activeTab === 'categories' ? 'border-primary font-medium' : 'border-transparent text-muted-foreground')}
        >
          {t('expenses.categories')}
        </button>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}
      {categoryError && activeTab === 'categories' && <p className="text-sm text-destructive">{categoryError}</p>}

      {activeTab === 'expenses' ? (
        <div className="overflow-x-auto rounded-lg border bg-card">
          <table className="w-full text-sm">
            <thead className="border-b bg-muted/50">
              <tr>
                <th className="p-3 text-start">{t('expenses.number')}</th>
                <th className="p-3 text-start">{t('common.reference')}</th>
                <th className="p-3 text-start">{t('common.amount')}</th>
                <th className="p-3 text-start">{t('common.category')}</th>
                <th className="p-3 text-start">{t('cash.account')}</th>
                <th className="p-3 text-start">{t('common.date')}</th>
                <th className="p-3 text-start">{t('common.status')}</th>
                <th className="p-3 text-start">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td className="p-4" colSpan={8}>{t('common.loading')}</td></tr>
              ) : items.length === 0 ? (
                <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
              ) : items.map((e) => (
                <tr key={e.expenseID} className="border-b last:border-0">
                  <td className="p-3 font-mono">{e.expenseNumber}</td>
                  <td className="p-3">{e.reference}</td>
                  <td className="p-3">{e.amount.toLocaleString()}</td>
                  <td className="p-3">{e.categoryName}</td>
                  <td className="p-3">{e.cashAccountName || '—'}</td>
                  <td className="p-3">{e.date}</td>
                  <td className="p-3">{e.status}</td>
                  <td className="p-3">
                    {e.status !== 'Cancelled' && (
                      <div className="flex gap-1">
                        <Button size="sm" variant="ghost" onClick={() => openEdit(e)}>{t('common.edit')}</Button>
                        <Button size="sm" variant="outline" onClick={() => setCancelTarget(e)}>{t('common.cancel')}</Button>
                      </div>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <div className="overflow-x-auto rounded-lg border bg-card">
          <table className="w-full text-sm">
            <thead className="border-b bg-muted/50">
              <tr>
                <th className="p-3 text-start">{t('expenses.categoryName')}</th>
                <th className="p-3 text-start">{t('common.type')}</th>
                <th className="p-3 text-start">{t('expenses.defaultAmount')}</th>
                <th className="p-3 text-start">{t('common.status')}</th>
                <th className="p-3 text-start">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td className="p-4" colSpan={5}>{t('common.loading')}</td></tr>
              ) : categories.length === 0 ? (
                <tr><td className="p-4 text-muted-foreground" colSpan={5}>{t('common.noData')}</td></tr>
              ) : categories.map((c) => (
                <tr key={c.expenseCategoryID} className="border-b last:border-0">
                  <td className="p-3">{c.name}</td>
                  <td className="p-3">{t(`expenses.categoryTypes.${c.type}`)}</td>
                  <td className="p-3">{c.defaultAmount.toLocaleString()}</td>
                  <td className="p-3">{c.isActive ? t('common.active') : t('common.inactive')}</td>
                  <td className="p-3">
                    <div className="flex gap-1">
                      <Button size="sm" variant="ghost" onClick={() => openEditCategory(c)}>{t('common.edit')}</Button>
                      <Button size="sm" variant="ghost" className="text-destructive" onClick={() => setDeleteCategoryTarget(c)}>
                        {t('common.delete')}
                      </Button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editingExpense ? t('expenses.editExpense') : t('expenses.newExpense')}
        fields={editingExpense ? editFields : createFields}
        initialValues={
          editingExpense
            ? {
                reference: editingExpense.reference,
                supplierID: editingExpense.supplierID ? String(editingExpense.supplierID) : '',
                notes: editingExpense.notes ?? '',
              }
            : { expenseDate: today, amount: 0 }
        }
        onSubmit={submitExpense}
        submitting={submitting}
        error={formError}
      />

      <EntityFormDialog
        open={categoryDialogOpen}
        onOpenChange={setCategoryDialogOpen}
        title={editingCategory ? t('expenses.editCategory') : t('expenses.newCategory')}
        fields={categoryFields}
        initialValues={
          editingCategory
            ? {
                name: editingCategory.name,
                type: String(CATEGORY_TYPES.find((x) => x.key === editingCategory.type)?.value ?? 6),
                defaultAmount: editingCategory.defaultAmount,
                isActive: editingCategory.isActive,
              }
            : { name: '', type: '6', defaultAmount: 0, isActive: true }
        }
        onSubmit={submitCategory}
        submitting={categorySubmitting}
        error={categoryError}
      />

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        onOpenChange={(open) => !open && setCancelTarget(null)}
        title={t('expenses.cancelExpense')}
        description={t('expenses.cancelConfirm', { number: cancelTarget?.expenseNumber ?? '' })}
        loading={cancelling}
        onConfirm={cancelExpense}
        confirmLabel={t('common.cancel')}
      />

      <ConfirmDialog
        open={Boolean(deleteCategoryTarget)}
        onOpenChange={(open) => !open && setDeleteCategoryTarget(null)}
        title={t('expenses.deleteCategory')}
        description={t('common.deleteConfirm', { name: deleteCategoryTarget?.name ?? '' })}
        loading={deletingCategory}
        onConfirm={removeCategory}
      />
    </div>
  );
}
