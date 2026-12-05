import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { custodyService, cashService, expensesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type {
  CashAccountDto,
  CustodyDto,
  CustodyEmployeeDto,
  ExpenseCategoryDto,
} from '@/api/types';

const STATUSES = ['Open', 'PartiallySettled', 'Closed', 'Cancelled'] as const;

export default function Custody() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<CustodyDto[]>([]);
  const [employees, setEmployees] = useState<CustodyEmployeeDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [categories, setCategories] = useState<ExpenseCategoryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');

  const [dialogOpen, setDialogOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const [settling, setSettling] = useState<CustodyDto | null>(null);
  const [spent, setSpent] = useState('');
  const [returned, setReturned] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [returnAccount, setReturnAccount] = useState('');
  const [settleDate, setSettleDate] = useState(new Date().toISOString().slice(0, 10));
  const [settleNotes, setSettleNotes] = useState('');
  const [settleError, setSettleError] = useState<string | null>(null);
  const [settleSubmitting, setSettleSubmitting] = useState(false);

  const today = new Date().toISOString().slice(0, 10);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, emps, accs, cats] = await Promise.all([
        custodyService.list(labId, { status: statusFilter || undefined, pageSize: 100 }),
        custodyService.employees(labId),
        cashService.accounts(labId, true),
        expensesService.categories(labId),
      ]);
      setItems(Array.isArray(list) ? list : []);
      setEmployees(Array.isArray(emps) ? emps : []);
      setAccounts(Array.isArray(accs) ? accs : []);
      setCategories(Array.isArray(cats) ? cats : []);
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

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return items;
    return items.filter((c) =>
      c.custodyNumber.toLowerCase().includes(term) ||
      (c.employeeName ?? '').toLowerCase().includes(term) ||
      (c.purpose ?? '').toLowerCase().includes(term),
    );
  }, [items, search]);

  const employeeOptions = useMemo(
    () => employees.map((e) => ({ value: String(e.employeeID), label: e.employeeName })),
    [employees],
  );
  const accountOptions = useMemo(
    () => accounts.map((a) => ({ value: String(a.cashAccountID), label: `${a.name} (${a.type})` })),
    [accounts],
  );

  const fields: FieldDef[] = [
    { name: 'employeeID', label: t('custody.employee'), type: 'select', required: true, options: employeeOptions },
    { name: 'amount', label: t('common.amount'), type: 'number', required: true, min: 0.01, step: '0.01' },
    { name: 'cashAccountID', label: t('cash.account'), type: 'select', required: true, options: accountOptions },
    { name: 'custodyDate', label: t('common.date'), type: 'date', required: true },
    { name: 'purpose', label: t('custody.purpose') },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const handleCreate = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      await custodyService.create({
        labID: labId,
        employeeID: Number(values.employeeID),
        amount: Number(values.amount),
        purpose: values.purpose ? String(values.purpose) : undefined,
        cashAccountID: Number(values.cashAccountID),
        custodyDate: String(values.custodyDate || today),
        notes: values.notes ? String(values.notes) : undefined,
      });
      setDialogOpen(false);
      await load();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const openSettle = (custody: CustodyDto) => {
    setSettling(custody);
    setSpent('');
    setReturned('');
    setCategoryId(categories[0] ? String(categories[0].expenseCategoryID) : '');
    setReturnAccount(String(custody.cashAccountID));
    setSettleDate(today);
    setSettleNotes('');
    setSettleError(null);
  };

  const handleSettle = async () => {
    if (!settling) return;
    setSettleError(null);
    const spentAmount = Number(spent || 0);
    const returnedAmount = Number(returned || 0);

    if (spentAmount < 0 || returnedAmount < 0) {
      setSettleError(t('custody.settlementNegative'));
      return;
    }
    if (spentAmount + returnedAmount <= 0) {
      setSettleError(t('custody.settlementEmpty'));
      return;
    }
    if (spentAmount + returnedAmount > settling.remaining + 0.0001) {
      setSettleError(t('custody.settlementExceeds'));
      return;
    }
    if (spentAmount > 0 && !categoryId) {
      setSettleError(t('custody.categoryRequired'));
      return;
    }

    setSettleSubmitting(true);
    try {
      await custodyService.settle(settling.custodyID, {
        amountSpent: spentAmount,
        amountReturned: returnedAmount,
        expenseCategoryID: spentAmount > 0 ? Number(categoryId) : undefined,
        cashAccountID: returnedAmount > 0 ? Number(returnAccount) : undefined,
        settlementDate: settleDate,
        notes: settleNotes || undefined,
      });
      setSettling(null);
      await load();
    } catch (err) {
      setSettleError(getErrorMessage(err));
    } finally {
      setSettleSubmitting(false);
    }
  };

  const cancelCustody = async (custody: CustodyDto) => {
    setActionError(null);
    try {
      await custodyService.cancel(custody.custodyID);
      await load();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('custody.title')}</h1>
        <div className="flex flex-wrap items-center gap-2">
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder={t('common.search')}
            className="h-9 w-44 rounded-md border border-input bg-transparent px-3 text-sm"
          />
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="h-9 rounded-md border border-input bg-transparent px-3 text-sm"
          >
            <option value="">{t('common.status')}: {t('common.all')}</option>
            {STATUSES.map((status) => (
              <option key={status} value={status}>{t(`custody.statuses.${status}`)}</option>
            ))}
          </select>
          <Button onClick={() => setDialogOpen(true)}>{t('common.add')}</Button>
        </div>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}
      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      <div className="rounded-lg border bg-card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="border-b bg-muted/50">
            <tr>
              <th className="p-3 text-start">{t('custody.number')}</th>
              <th className="p-3 text-start">{t('custody.employee')}</th>
              <th className="p-3 text-start">{t('common.date')}</th>
              <th className="p-3 text-start">{t('common.amount')}</th>
              <th className="p-3 text-start">{t('custody.spent')}</th>
              <th className="p-3 text-start">{t('custody.returned')}</th>
              <th className="p-3 text-start">{t('custody.remaining')}</th>
              <th className="p-3 text-start">{t('common.status')}</th>
              <th className="p-3 text-start">{t('common.actions')}</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td className="p-4" colSpan={9}>{t('common.loading')}</td></tr>
            ) : filtered.length === 0 ? (
              <tr><td className="p-4 text-muted-foreground" colSpan={9}>{t('common.noData')}</td></tr>
            ) : filtered.map((c) => (
              <tr key={c.custodyID} className="border-b last:border-0">
                <td className="p-3 font-mono">{c.custodyNumber}</td>
                <td className="p-3">{c.employeeName || '-'}</td>
                <td className="p-3">{c.custodyDate}</td>
                <td className="p-3">{c.amount}</td>
                <td className="p-3">{c.totalSpent}</td>
                <td className="p-3">{c.totalReturned}</td>
                <td className="p-3">{c.remaining}</td>
                <td className="p-3">{t(`custody.statuses.${c.status}`)}</td>
                <td className="p-3">
                  <div className="flex flex-wrap gap-2">
                    {(c.status === 'Open' || c.status === 'PartiallySettled') && (
                      <Button size="sm" onClick={() => openSettle(c)}>{t('custody.settle')}</Button>
                    )}
                    {c.status === 'Open' && c.totalSpent === 0 && c.totalReturned === 0 && (
                      <Button size="sm" variant="outline" onClick={() => void cancelCustody(c)}>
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

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={t('custody.newCustody')}
        fields={fields}
        initialValues={{ custodyDate: today }}
        onSubmit={handleCreate}
        submitting={submitting}
        error={formError}
      />

      <EntityFormDialog
        open={settling !== null}
        onOpenChange={(open) => { if (!open) setSettling(null); }}
        title={`${t('custody.settle')} - ${settling?.custodyNumber ?? ''}`}
        fields={[]}
        initialValues={{}}
        onSubmit={handleSettle}
        submitting={settleSubmitting}
        error={settleError}
        submitLabel={t('custody.settle')}
      >
        <div className="space-y-3">
          <p className="text-sm text-muted-foreground">
            {t('custody.remaining')}: <strong>{settling?.remaining ?? 0}</strong>
          </p>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('custody.amountSpent')}
              value={spent}
              onChange={(e) => setSpent(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('custody.amountReturned')}
              value={returned}
              onChange={(e) => setReturned(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <select
              value={categoryId}
              onChange={(e) => setCategoryId(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            >
              <option value="">{t('custody.expenseCategory')}</option>
              {categories.map((cat) => (
                <option key={cat.expenseCategoryID} value={cat.expenseCategoryID}>{cat.name}</option>
              ))}
            </select>
            <select
              value={returnAccount}
              onChange={(e) => setReturnAccount(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            >
              <option value="">{t('cash.account')}</option>
              {accounts.map((a) => (
                <option key={a.cashAccountID} value={a.cashAccountID}>{a.name} ({a.type})</option>
              ))}
            </select>
            <input
              type="date"
              value={settleDate}
              onChange={(e) => setSettleDate(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
            <input
              type="text"
              placeholder={t('common.notes')}
              value={settleNotes}
              onChange={(e) => setSettleNotes(e.target.value)}
              className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
            />
          </div>

          {settling && settling.settlements.length > 0 && (
            <div className="rounded-md border">
              <table className="w-full text-xs">
                <thead className="border-b bg-muted/50">
                  <tr>
                    <th className="p-2 text-start">{t('common.date')}</th>
                    <th className="p-2 text-start">{t('custody.spent')}</th>
                    <th className="p-2 text-start">{t('custody.returned')}</th>
                    <th className="p-2 text-start">{t('custody.expenseCategory')}</th>
                  </tr>
                </thead>
                <tbody>
                  {settling.settlements.map((s) => (
                    <tr key={s.settlementID} className="border-b last:border-0">
                      <td className="p-2">{s.settlementDate}</td>
                      <td className="p-2">{s.amountSpent}</td>
                      <td className="p-2">{s.amountReturned}</td>
                      <td className="p-2">{s.expenseCategoryName || '-'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </EntityFormDialog>
    </div>
  );
}
