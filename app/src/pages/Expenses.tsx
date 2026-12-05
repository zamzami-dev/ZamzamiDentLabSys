import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { expensesService, cashService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type { ExpenseDto, ExpenseCategoryDto, CashAccountDto } from '@/api/types';

export default function Expenses() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<ExpenseDto[]>([]);
  const [categories, setCategories] = useState<ExpenseCategoryDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, cats, accs] = await Promise.all([
        expensesService.list(labId, { pageSize: 100 }),
        expensesService.categories(labId),
        cashService.accounts(labId, true),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setCategories(Array.isArray(cats) ? cats : []);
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
  }, [labId]);

  const categoryOptions = useMemo(
    () => categories.filter((c) => c.isActive).map((c) => ({ value: String(c.expenseCategoryID), label: c.name })),
    [categories],
  );

  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  const today = new Date().toISOString().slice(0, 10);

  const fields: FieldDef[] = [
    { name: 'reference', label: t('common.reference'), required: true },
    { name: 'amount', label: t('common.amount'), type: 'number', required: true, min: 0.01, step: '0.01' },
    {
      name: 'expenseCategoryID',
      label: t('common.category'),
      type: 'select',
      required: true,
      options: categoryOptions,
    },
    {
      name: 'cashAccountID',
      label: t('cash.account'),
      type: 'select',
      required: true,
      options: accountOptions,
    },
    { name: 'expenseDate', label: t('common.date'), type: 'date', required: true },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const handleCreate = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      await expensesService.create({
        reference: String(values.reference),
        amount: Number(values.amount),
        expenseCategoryID: Number(values.expenseCategoryID),
        cashAccountID: Number(values.cashAccountID),
        expenseDate: String(values.expenseDate || today),
        notes: values.notes ? String(values.notes) : undefined,
        labId,
      });
      setDialogOpen(false);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleCancel = async (expenseID: number) => {
    setActionError(null);
    try {
      await expensesService.cancel(expenseID);
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('nav.expenses')}</h1>
        <Button onClick={() => setDialogOpen(true)}>{t('common.add')}</Button>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('common.id')}</th>
              <th className="p-3 text-start">{t('common.reference')}</th>
              <th className="p-3 text-start">{t('common.amount')}</th>
              <th className="p-3 text-start">{t('common.category')}</th>
              <th className="p-3 text-start">{t('common.date')}</th>
              <th className="p-3 text-start">{t('common.status')}</th>
              <th className="p-3 text-start">{t('common.actions')}</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td className="p-4" colSpan={7}>{t('common.loading')}</td></tr>
            ) : items.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={7}>{t('common.noData')}</td></tr>
            ) : items.map((e) => (
              <tr key={e.expenseID} className="border-b last:border-0">
                <td className="p-3">{e.expenseID}</td>
                <td className="p-3">{e.reference}</td>
                <td className="p-3">{e.amount}</td>
                <td className="p-3">{e.categoryName}</td>
                <td className="p-3">{e.date}</td>
                <td className="p-3">{e.status}</td>
                <td className="p-3">
                  {e.status !== 'Cancelled' && (
                    <Button size="sm" variant="outline" onClick={() => void handleCancel(e.expenseID)}>
                      {t('common.cancel')}
                    </Button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={t('expenses.newExpense')}
        fields={fields}
        initialValues={{ expenseDate: today }}
        onSubmit={handleCreate}
        submitting={submitting}
        error={formError}
      />
    </div>
  );
}
