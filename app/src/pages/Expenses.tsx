import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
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
import { expensesService, cashService, suppliersService } from '@/api/services';
import { localizedText } from '@/api/mappers';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { cn } from '@/lib/utils';
import type { ExpenseDto, ExpenseCategoryDto, CashAccountDto, SupplierDto } from '@/api/types';

const CATEGORY_TYPES = [
  { value: '1', key: 'Rent' },
  { value: '2', key: 'Utilities' },
  { value: '3', key: 'Supplies' },
  { value: '4', key: 'Travel' },
  { value: '5', key: 'Equipment' },
  { value: '6', key: 'Other' },
];

const STATUS_COLORS: Record<string, string> = {
  Pending: 'bg-amber-100 text-amber-700 border-amber-200',
  Approved: 'bg-sky-100 text-sky-700 border-sky-200',
  Rejected: 'bg-rose-100 text-rose-700 border-rose-200',
  Paid: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Cancelled: 'bg-slate-100 text-slate-700 border-slate-200',
};

interface ExpenseFilters {
  search: string;
  categoryId: string;
}

const EMPTY_FILTERS: ExpenseFilters = { search: '', categoryId: '' };

export default function Expenses() {
  const { t, i18n } = useTranslation();
  const { money, date } = useFormat();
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

  const [draft, setDraft] = useState<ExpenseFilters>(EMPTY_FILTERS);
  const [filters, setFilters] = useState<ExpenseFilters>(EMPTY_FILTERS);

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
        expensesService.list(labId, {
          categoryId: filters.categoryId ? Number(filters.categoryId) : undefined,
          search: filters.search || undefined,
          pageSize: 200,
        }),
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
  }, [labId, filters]);

  const pagination = usePagination(items, 25);

  const categoryLabel = (name: string) =>
    name ? t(`expenses.categoryTypes.${name}`, { defaultValue: name }) : '—';

  const categoryOptions = useMemo(
    () => categories.filter((c) => c.isActive).map((c) => ({
      value: String(c.expenseCategoryID),
      label: localizedText(i18n.language, categoryLabel(c.name), c.nameAr),
    })),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [categories, t, i18n.language],
  );

  const accountLabel = (account: CashAccountDto) =>
    `${localizedText(i18n.language, account.name, account.nameAr)} (${t(`cash.accountTypes.${account.type.toLowerCase()}`, account.type)})`;

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: accountLabel(a) })),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [accounts, t, i18n.language],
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
    { name: 'nameAr', label: t('expenses.categoryNameAr'), maxLength: 100 },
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
        nameAr: values.nameAr ? String(values.nameAr) : null,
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

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}
      {categoryError && activeTab === 'categories' && <p className="text-sm text-destructive">{categoryError}</p>}

      <Tabs value={activeTab} onValueChange={(value) => setActiveTab(value as 'expenses' | 'categories')}>
        <TabsList className="mb-3">
          <TabsTrigger value="expenses">{t('nav.expenses')}</TabsTrigger>
          <TabsTrigger value="categories">{t('expenses.categories')}</TabsTrigger>
        </TabsList>

        <TabsContent value="expenses" className="space-y-3">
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
            <FilterField label={t('common.search')} htmlFor="expense-search">
              <input
                id="expense-search"
                type="search"
                value={draft.search}
                onChange={(e) => setDraft({ ...draft, search: e.target.value })}
                onKeyDown={(e) => { if (e.key === 'Enter') setFilters({ ...draft }); }}
                placeholder={t('expenses.searchPlaceholder')}
                className={cn(filterControlClass, 'w-full')}
              />
            </FilterField>
            <FilterField label={t('expenses.filters.category')} htmlFor="expense-category">
              <select
                id="expense-category"
                value={draft.categoryId}
                onChange={(e) => setDraft({ ...draft, categoryId: e.target.value })}
                className={cn(filterControlClass, 'w-full')}
              >
                <option value="">{t('expenses.filters.allCategories')}</option>
                {categoryOptions.map((option) => (
                  <option key={option.value} value={option.value}>{option.label}</option>
                ))}
              </select>
            </FilterField>
          </FilterBar>

          <Card>
            <CardContent className="p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('expenses.number')}</TableHead>
                    <TableHead>{t('common.reference')}</TableHead>
                    <TableHead className="text-end">{t('common.amount')}</TableHead>
                    <TableHead>{t('common.category')}</TableHead>
                    <TableHead>{t('cash.account')}</TableHead>
                    <TableHead>{t('common.date')}</TableHead>
                    <TableHead>{t('common.status')}</TableHead>
                    <TableHead>{t('common.actions')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {loading ? (
                    <TableRow><TableCell colSpan={8} className="p-4">{t('common.loading')}</TableCell></TableRow>
                  ) : pagination.total === 0 ? (
                    <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noFilterResults')}</TableCell></TableRow>
                  ) : pagination.paged.map((e) => (
                    <TableRow key={e.expenseID}>
                      <TableCell className="font-mono">{e.expenseNumber}</TableCell>
                      <TableCell>{e.reference}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(e.amount)}</TableCell>
                      <TableCell>{categoryLabel(e.categoryName)}</TableCell>
                      <TableCell>{e.cashAccountName || '—'}</TableCell>
                      <TableCell className="tabular-nums">{date(e.date)}</TableCell>
                      <TableCell>
                        <Badge variant="outline" className={STATUS_COLORS[e.status] ?? ''}>
                          {t(`expenses.statuses.${e.status}`, e.status)}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        {e.status !== 'Cancelled' && (
                          <div className="flex gap-1">
                            <Button size="sm" variant="ghost" onClick={() => openEdit(e)}>{t('common.edit')}</Button>
                            <Button size="sm" variant="outline" onClick={() => setCancelTarget(e)}>{t('common.cancel')}</Button>
                          </div>
                        )}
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
        </TabsContent>

        <TabsContent value="categories">
          <Card>
            <CardContent className="p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('expenses.categoryName')}</TableHead>
                    <TableHead>{t('common.type')}</TableHead>
                    <TableHead className="text-end">{t('expenses.defaultAmount')}</TableHead>
                    <TableHead>{t('common.status')}</TableHead>
                    <TableHead>{t('common.actions')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {loading ? (
                    <TableRow><TableCell colSpan={5} className="p-4">{t('common.loading')}</TableCell></TableRow>
                  ) : categories.length === 0 ? (
                    <TableRow><TableCell colSpan={5} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : categories.map((c) => (
                    <TableRow key={c.expenseCategoryID}>
                      <TableCell>{localizedText(i18n.language, categoryLabel(c.name), c.nameAr)}</TableCell>
                      <TableCell>{t(`expenses.categoryTypes.${c.type}`, c.type)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.defaultAmount)}</TableCell>
                      <TableCell>
                        <Badge variant={c.isActive ? 'default' : 'secondary'}>
                          {c.isActive ? t('common.active') : t('common.inactive')}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        <div className="flex gap-1">
                          <Button size="sm" variant="ghost" onClick={() => openEditCategory(c)}>{t('common.edit')}</Button>
                          <Button size="sm" variant="ghost" className="text-destructive" onClick={() => setDeleteCategoryTarget(c)}>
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
        </TabsContent>
      </Tabs>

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
                nameAr: editingCategory.nameAr ?? '',
                type: String(CATEGORY_TYPES.find((x) => x.key === editingCategory.type)?.value ?? 6),
                defaultAmount: editingCategory.defaultAmount,
                isActive: editingCategory.isActive,
              }
            : { name: '', nameAr: '', type: '6', defaultAmount: 0, isActive: true }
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
