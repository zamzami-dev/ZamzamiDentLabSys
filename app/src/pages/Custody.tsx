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
import { FilterBar, FilterField, filterControlClass } from '@/components/common/FilterBar';
import { Pagination, usePagination } from '@/components/common/Pagination';
import { custodyService, cashService, expensesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import { cn } from '@/lib/utils';
import type {
  CashAccountDto,
  CustodyDto,
  CustodyEmployeeDto,
  ExpenseCategoryDto,
} from '@/api/types';

const STATUSES = ['Open', 'PartiallySettled', 'Closed', 'Cancelled'] as const;

const STATUS_COLORS: Record<string, string> = {
  Open: 'bg-sky-100 text-sky-700 border-sky-200',
  PartiallySettled: 'bg-amber-100 text-amber-700 border-amber-200',
  Closed: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Cancelled: 'bg-slate-100 text-slate-700 border-slate-200',
};

interface CustodyFilters {
  status: string;
  employeeId: string;
  search: string;
}

const EMPTY_FILTERS: CustodyFilters = { status: '', employeeId: '', search: '' };

export default function Custody() {
  const { t } = useTranslation();
  const { money, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [items, setItems] = useState<CustodyDto[]>([]);
  const [employees, setEmployees] = useState<CustodyEmployeeDto[]>([]);
  const [accounts, setAccounts] = useState<CashAccountDto[]>([]);
  const [categories, setCategories] = useState<ExpenseCategoryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const [draft, setDraft] = useState<CustodyFilters>(EMPTY_FILTERS);
  const [filters, setFilters] = useState<CustodyFilters>(EMPTY_FILTERS);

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
        custodyService.list(labId, {
          status: filters.status || undefined,
          employeeId: filters.employeeId ? Number(filters.employeeId) : undefined,
          search: filters.search || undefined,
          pageSize: 200,
        }),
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
  }, [labId, filters]);

  const pagination = usePagination(items, 25);

  const employeeOptions = useMemo(
    () => employees.map((e) => ({ value: String(e.employeeID), label: e.employeeName })),
    [employees],
  );
  const accountOptions = useMemo(
    () => accounts.map((a) => ({
      value: String(a.cashAccountID),
      label: `${a.name} (${t(`cash.accountTypes.${a.type.toLowerCase()}`, a.type)})`,
    })),
    [accounts, t],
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
        <Button onClick={() => setDialogOpen(true)}>{t('custody.newCustody')}</Button>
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
        <FilterField label={t('common.status')} htmlFor="custody-status">
          <select
            id="custody-status"
            value={draft.status}
            onChange={(e) => setDraft({ ...draft, status: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('common.status')}: {t('common.all')}</option>
            {STATUSES.map((status) => (
              <option key={status} value={status}>{t(`custody.statuses.${status}`)}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('custody.filters.employee')} htmlFor="custody-employee">
          <select
            id="custody-employee"
            value={draft.employeeId}
            onChange={(e) => setDraft({ ...draft, employeeId: e.target.value })}
            className={cn(filterControlClass, 'w-full')}
          >
            <option value="">{t('custody.filters.allEmployees')}</option>
            {employeeOptions.map((option) => (
              <option key={option.value} value={option.value}>{option.label}</option>
            ))}
          </select>
        </FilterField>
        <FilterField label={t('common.search')} htmlFor="custody-search">
          <input
            id="custody-search"
            type="search"
            value={draft.search}
            onChange={(e) => setDraft({ ...draft, search: e.target.value })}
            onKeyDown={(e) => { if (e.key === 'Enter') setFilters({ ...draft }); }}
            placeholder={t('custody.searchPlaceholder')}
            className={cn(filterControlClass, 'w-full')}
          />
        </FilterField>
      </FilterBar>

      <Card>
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t('custody.number')}</TableHead>
                <TableHead>{t('custody.employee')}</TableHead>
                <TableHead>{t('common.date')}</TableHead>
                <TableHead className="text-end">{t('common.amount')}</TableHead>
                <TableHead className="text-end">{t('custody.spent')}</TableHead>
                <TableHead className="text-end">{t('custody.returned')}</TableHead>
                <TableHead className="text-end">{t('custody.remaining')}</TableHead>
                <TableHead>{t('common.status')}</TableHead>
                <TableHead>{t('common.actions')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {loading ? (
                <TableRow><TableCell colSpan={9} className="p-4">{t('common.loading')}</TableCell></TableRow>
              ) : pagination.total === 0 ? (
                <TableRow><TableCell colSpan={9} className="p-4 text-muted-foreground">{t('common.noFilterResults')}</TableCell></TableRow>
              ) : pagination.paged.map((c) => (
                <TableRow key={c.custodyID}>
                  <TableCell className="font-mono">{c.custodyNumber}</TableCell>
                  <TableCell>{c.employeeName || '—'}</TableCell>
                  <TableCell className="tabular-nums">{date(c.custodyDate)}</TableCell>
                  <TableCell className="text-end tabular-nums">{money(c.amount)}</TableCell>
                  <TableCell className="text-end tabular-nums">{money(c.totalSpent)}</TableCell>
                  <TableCell className="text-end tabular-nums">{money(c.totalReturned)}</TableCell>
                  <TableCell className="text-end font-medium tabular-nums">{money(c.remaining)}</TableCell>
                  <TableCell>
                    <Badge variant="outline" className={STATUS_COLORS[c.status] ?? ''}>
                      {t(`custody.statuses.${c.status}`, c.status)}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <div className="flex flex-wrap gap-1">
                      {(c.status === 'Open' || c.status === 'PartiallySettled') && (
                        <Button size="sm" onClick={() => openSettle(c)}>{t('custody.settle')}</Button>
                      )}
                      {c.status === 'Open' && c.totalSpent === 0 && c.totalReturned === 0 && (
                        <Button size="sm" variant="outline" onClick={() => void cancelCustody(c)}>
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
            {t('custody.remaining')}: <strong className="tabular-nums">{money(settling?.remaining ?? 0)}</strong>
          </p>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('custody.amountSpent')}
              value={spent}
              onChange={(e) => setSpent(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            />
            <input
              type="number"
              min="0"
              step="0.01"
              placeholder={t('custody.amountReturned')}
              value={returned}
              onChange={(e) => setReturned(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            />
            <select
              value={categoryId}
              onChange={(e) => setCategoryId(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            >
              <option value="">{t('custody.expenseCategory')}</option>
              {categories.map((cat) => (
                <option key={cat.expenseCategoryID} value={cat.expenseCategoryID}>{cat.name}</option>
              ))}
            </select>
            <select
              value={returnAccount}
              onChange={(e) => setReturnAccount(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            >
              <option value="">{t('cash.account')}</option>
              {accounts.map((a) => (
                <option key={a.cashAccountID} value={a.cashAccountID}>
                  {a.name} ({t(`cash.accountTypes.${a.type.toLowerCase()}`, a.type)})
                </option>
              ))}
            </select>
            <input
              type="date"
              value={settleDate}
              onChange={(e) => setSettleDate(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            />
            <input
              type="text"
              placeholder={t('common.notes')}
              value={settleNotes}
              onChange={(e) => setSettleNotes(e.target.value)}
              className={cn(filterControlClass, 'w-full')}
            />
          </div>

          {settling && settling.settlements.length > 0 && (
            <div className="rounded-md border">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('common.date')}</TableHead>
                    <TableHead>{t('custody.spent')}</TableHead>
                    <TableHead>{t('custody.returned')}</TableHead>
                    <TableHead>{t('custody.expenseCategory')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {settling.settlements.map((s) => (
                    <TableRow key={s.settlementID}>
                      <TableCell className="tabular-nums">{date(s.settlementDate)}</TableCell>
                      <TableCell className="tabular-nums">{money(s.amountSpent)}</TableCell>
                      <TableCell className="tabular-nums">{money(s.amountReturned)}</TableCell>
                      <TableCell>{s.expenseCategoryName || '—'}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </div>
      </EntityFormDialog>
    </div>
  );
}
