import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { cashService } from '@/api/services';
import { localizedText } from '@/api/mappers';
import type { CashAccountDto, CashTransactionDto, CashSummaryDto, CashAccountType } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { ErrorState, LoadingState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';
import { cn } from '@/lib/utils';

const TRANSACTION_CATEGORIES = [
  'InvoicePayment',
  'PurchasePayment',
  'Expense',
  'Salary',
  'ReceiptVoucher',
  'PaymentVoucher',
  'CustodyOut',
  'CustodyReturn',
  'Transfer',
  'Adjustment',
];

interface Filters {
  accountId: string;
  category: string;
  from: string;
  to: string;
  search: string;
}

const emptyFilters: Filters = { accountId: '', category: '', from: '', to: '', search: '' };

export default function Cash() {
  const { t, i18n } = useTranslation();
  const { money, number, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [activeTab, setActiveTab] = useState<'accounts' | 'transactions' | 'summary'>('accounts');

  const { data: accountsData, loading: accountsLoading, error: accountsError, reload: reloadAccounts } =
    useAsyncData<CashAccountDto[]>(
      async () => (await cashService.accounts(labId, false)).sort((a, b) => a.type.localeCompare(b.type) || a.name.localeCompare(b.name)),
      [labId],
    );

  const { data: summaryData, loading: summaryLoading, error: summaryError, reload: reloadSummary } =
    useAsyncData<CashSummaryDto>(async () => await cashService.summary(labId), [labId]);

  const [filters, setFilters] = useState<Filters>(emptyFilters);
  const [applied, setApplied] = useState<Filters>(emptyFilters);
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const { data: transactionsData, loading: transactionsLoading, error: transactionsError, reload: reloadTransactions } =
    useAsyncData(
      async () => await cashService.transactions(labId, {
        accountId: applied.accountId ? Number(applied.accountId) : undefined,
        category: applied.category || undefined,
        from: applied.from || undefined,
        to: applied.to || undefined,
        search: applied.search || undefined,
        page,
        pageSize,
      }),
      [labId, applied, page],
    );

  const accounts = useMemo(() => accountsData ?? [], [accountsData]);
  const transactions = transactionsData?.items ?? [];

  const [accountDialogOpen, setAccountDialogOpen] = useState(false);
  const [editingAccount, setEditingAccount] = useState<CashAccountDto | null>(null);
  const [accountSubmitting, setAccountSubmitting] = useState(false);
  const [accountError, setAccountError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<CashAccountDto | null>(null);
  const [deleting, setDeleting] = useState(false);

  const [transferOpen, setTransferOpen] = useState(false);
  const [transferSubmitting, setTransferSubmitting] = useState(false);
  const [transferError, setTransferError] = useState<string | null>(null);

  const totalCash = summaryData?.totalCash ?? 0;
  const totalBank = summaryData?.totalBank ?? 0;
  const total = summaryData?.total ?? 0;
  const today = new Date().toISOString().slice(0, 10);

  const accountOptions = useMemo(
    () => accounts.map((a) => ({
      value: String(a.cashAccountID),
      label: `${localizedText(i18n.language, a.name, a.nameAr)} (${t(`cash.accountTypes.${a.type.toLowerCase()}`)})`,
    })),
    [accounts, t, i18n.language],
  );

  const categoryLabel = (category: string) => {
    const key = `cash.category${category}`;
    const label = t(key);
    return label === key ? category : label;
  };

  const accountFields: FieldDef[] = [
    { name: 'name', label: t('cash.accountName'), required: true, minLength: 2, maxLength: 100 },
    { name: 'nameAr', label: t('cash.accountNameAr'), maxLength: 100 },
    {
      name: 'type',
      label: t('cash.accountType'),
      type: 'select',
      required: true,
      options: [
        { value: 'Cash', label: t('cash.accountTypes.cash') },
        { value: 'Bank', label: t('cash.accountTypes.bank') },
      ],
    },
    { name: 'openingBalance', label: t('cash.openingBalance'), type: 'number', min: 0, step: '0.01' },
    { name: 'isActive', label: t('common.active'), type: 'checkbox' },
  ];

  const transferFields: FieldDef[] = [
    { name: 'fromCashAccountID', label: t('cash.fromAccount'), type: 'select', required: true, options: accountOptions },
    { name: 'toCashAccountID', label: t('cash.toAccount'), type: 'select', required: true, options: accountOptions },
    { name: 'amount', label: t('common.amount'), type: 'number', required: true, min: 0.01, step: '0.01' },
    { name: 'date', label: t('common.date'), type: 'date', required: true },
    { name: 'description', label: t('common.description'), type: 'textarea' },
  ];

  const openCreateAccount = () => {
    setEditingAccount(null);
    setAccountError(null);
    setAccountDialogOpen(true);
  };

  const openEditAccount = (account: CashAccountDto) => {
    setEditingAccount(account);
    setAccountError(null);
    setAccountDialogOpen(true);
  };

  const submitAccount = async (values: Record<string, unknown>) => {
    setAccountSubmitting(true);
    setAccountError(null);
    try {
      const payload = {
        name: String(values.name ?? ''),
        nameAr: values.nameAr ? String(values.nameAr) : null,
        type: (String(values.type ?? 'Cash') as CashAccountType),
        openingBalance: Number(values.openingBalance ?? 0),
        isActive: Boolean(values.isActive),
      };
      if (editingAccount) {
        await cashService.updateAccount(editingAccount.cashAccountID, {
          cashAccountID: editingAccount.cashAccountID,
          ...payload,
        });
      } else {
        await cashService.createAccount(payload);
      }
      setAccountDialogOpen(false);
      await Promise.all([reloadAccounts(), reloadSummary(), reloadTransactions()]);
    } catch (err) {
      setAccountError(getErrorMessage(err));
    } finally {
      setAccountSubmitting(false);
    }
  };

  const deleteAccount = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await cashService.deleteAccount(deleteTarget.cashAccountID);
      setDeleteTarget(null);
      await Promise.all([reloadAccounts(), reloadSummary()]);
    } catch (err) {
      setAccountError(getErrorMessage(err));
      setDeleteTarget(null);
    } finally {
      setDeleting(false);
    }
  };

  const submitTransfer = async (values: Record<string, unknown>) => {
    if (values.fromCashAccountID === values.toCashAccountID) {
      setTransferError(t('cash.sameAccountError'));
      return;
    }
    setTransferSubmitting(true);
    setTransferError(null);
    try {
      await cashService.createTransfer({
        fromCashAccountID: Number(values.fromCashAccountID),
        toCashAccountID: Number(values.toCashAccountID),
        amount: Number(values.amount),
        date: String(values.date || today),
        description: values.description ? String(values.description) : undefined,
      });
      setTransferOpen(false);
      await Promise.all([reloadAccounts(), reloadSummary(), reloadTransactions()]);
    } catch (err) {
      setTransferError(getErrorMessage(err));
    } finally {
      setTransferSubmitting(false);
    }
  };

  const applyFilters = () => {
    setPage(1);
    setApplied({ ...filters });
  };

  const resetFilters = () => {
    setFilters(emptyFilters);
    setApplied(emptyFilters);
    setPage(1);
  };

  const tabButton = (key: 'accounts' | 'transactions' | 'summary') => (
    <button
      onClick={() => setActiveTab(key)}
      className={cn(
        'border-b-2 pb-1 px-1',
        activeTab === key ? 'border-primary font-medium' : 'border-transparent text-muted-foreground',
      )}
    >
      {t(`cash.tabs.${key}`)}
    </button>
  );

  return (
    <div className="space-y-4">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">{t('cash.title')}</h1>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" onClick={() => { setTransferError(null); setTransferOpen(true); }}>
            {t('cash.transfer')}
          </Button>
          <Button onClick={openCreateAccount}>{t('cash.addAccount')}</Button>
        </div>
      </div>

      {/* Summary bar */}
      <div className="mb-6 grid grid-cols-2 gap-4 md:grid-cols-4">
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.totalCash')}</p>
            <p className="text-2xl font-bold tabular-nums">{money(totalCash)}</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.totalBank')}</p>
            <p className="text-2xl font-bold tabular-nums">{money(totalBank)}</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.total')}</p>
            <p className="text-2xl font-bold text-primary tabular-nums">{money(total)}</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.accountsCount')}</p>
            <p className="text-2xl font-bold tabular-nums">{number(accounts.length)}</p>
          </CardContent>
        </Card>
      </div>

      <div className="mb-4 flex gap-3">
        {tabButton('accounts')}
        {tabButton('transactions')}
        {tabButton('summary')}
      </div>

      {activeTab === 'accounts' && (
        <div>
          {accountsLoading ? (
            <LoadingState />
          ) : accountsError ? (
            <ErrorState message={accountsError} onRetry={reloadAccounts} />
          ) : accounts.length === 0 ? (
            <p className="text-muted-foreground">{t('cash.noAccountsYet')}</p>
          ) : (
            <Card>
              <CardContent>
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('cash.accountName')}</TableHead>
                      <TableHead>{t('cash.accountType')}</TableHead>
                      <TableHead className="text-end">{t('cash.openingBalance')}</TableHead>
                      <TableHead className="text-end">{t('cash.currentBalance')}</TableHead>
                      <TableHead>{t('common.status')}</TableHead>
                      <TableHead>{t('common.actions')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {accounts.map((account) => (
                      <TableRow key={account.cashAccountID}>
                        <TableCell>{localizedText(i18n.language, account.name, account.nameAr)}</TableCell>
                        <TableCell>{t(`cash.accountTypes.${account.type.toLowerCase()}`)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(account.openingBalance)}</TableCell>
                        <TableCell className="text-end font-medium tabular-nums">{money(account.currentBalance)}</TableCell>
                        <TableCell>{account.isActive ? t('common.active') : t('common.inactive')}</TableCell>
                        <TableCell>
                          <div className="flex gap-1">
                            <Button variant="ghost" size="sm" onClick={() => openEditAccount(account)}>
                              {t('common.edit')}
                            </Button>
                            <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setDeleteTarget(account)}>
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
          )}
        </div>
      )}

      {activeTab === 'transactions' && (
        <div className="space-y-4">
          <Card>
            <CardContent className="p-4">
              <div className="grid grid-cols-1 gap-3 md:grid-cols-6">
                <select
                  value={filters.accountId}
                  onChange={(e) => setFilters({ ...filters, accountId: e.target.value })}
                  className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
                >
                  <option value="">{t('cash.filterAccount')}</option>
                  {accounts.map((a) => (
                    <option key={a.cashAccountID} value={a.cashAccountID}>{localizedText(i18n.language, a.name, a.nameAr)}</option>
                  ))}
                </select>
                <select
                  value={filters.category}
                  onChange={(e) => setFilters({ ...filters, category: e.target.value })}
                  className="h-9 rounded-md border border-input bg-transparent px-2 text-sm"
                >
                  <option value="">{t('cash.filterCategory')}</option>
                  {TRANSACTION_CATEGORIES.map((c) => (
                    <option key={c} value={c}>{categoryLabel(c)}</option>
                  ))}
                </select>
                <Input type="date" value={filters.from} onChange={(e) => setFilters({ ...filters, from: e.target.value })} />
                <Input type="date" value={filters.to} onChange={(e) => setFilters({ ...filters, to: e.target.value })} />
                <Input
                  placeholder={t('common.search')}
                  value={filters.search}
                  onChange={(e) => setFilters({ ...filters, search: e.target.value })}
                />
                <div className="flex gap-2">
                  <Button size="sm" onClick={applyFilters}>{t('common.apply')}</Button>
                  <Button size="sm" variant="outline" onClick={resetFilters}>{t('common.reset')}</Button>
                </div>
              </div>
            </CardContent>
          </Card>

          {transactionsLoading ? (
            <LoadingState />
          ) : transactionsError ? (
            <ErrorState message={transactionsError} onRetry={reloadTransactions} />
          ) : transactions.length === 0 ? (
            <p className="text-muted-foreground">{t('cash.noTransactionsYet')}</p>
          ) : (
            <Card>
              <CardContent>
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('common.date')}</TableHead>
                      <TableHead>{t('cash.account')}</TableHead>
                      <TableHead>{t('cash.direction')}</TableHead>
                      <TableHead className="text-end">{t('common.amount')}</TableHead>
                      <TableHead>{t('common.category')}</TableHead>
                      <TableHead>{t('cash.party')}</TableHead>
                      <TableHead>{t('common.reference')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {transactions.map((tx: CashTransactionDto) => (
                      <TableRow key={tx.cashTransactionID}>
                        <TableCell className="tabular-nums">{date(tx.transactionDate)}</TableCell>
                        <TableCell>{tx.cashAccountName}</TableCell>
                        <TableCell>{tx.direction === 'In' ? t('cash.directionIn') : t('cash.directionOut')}</TableCell>
                        <TableCell className={cn(
                          'text-end tabular-nums',
                          tx.direction === 'In' ? 'text-green-600' : 'text-red-600',
                        )}>
                          {money(tx.amount)}
                        </TableCell>
                        <TableCell>{categoryLabel(tx.category)}</TableCell>
                        <TableCell>{tx.partyName || '—'}</TableCell>
                        <TableCell>{tx.reference || '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
                <div className="mt-3 flex items-center justify-between text-sm text-muted-foreground">
                  <span>{t('common.totalRecords', { count: transactionsData?.totalCount ?? 0 })}</span>
                  <div className="flex items-center gap-2">
                    <Button size="sm" variant="outline" disabled={page <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>
                      {t('common.previous')}
                    </Button>
                    <span>{t('common.pageInfo', { page, total: Math.max(1, transactionsData?.totalPages ?? 1) })}</span>
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={!transactionsData?.hasNextPage}
                      onClick={() => setPage((p) => p + 1)}
                    >
                      {t('common.next')}
                    </Button>
                  </div>
                </div>
              </CardContent>
            </Card>
          )}
        </div>
      )}

      {activeTab === 'summary' && (
        <div>
          {summaryLoading ? (
            <LoadingState />
          ) : summaryError ? (
            <ErrorState message={summaryError} onRetry={reloadSummary} />
          ) : (
            <Card>
              <CardContent>
                <div className="grid grid-cols-1 gap-6 md:grid-cols-3">
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.totalCash')}</p>
                    <p className="text-3xl font-bold text-primary tabular-nums">{money(totalCash)}</p>
                  </div>
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.totalBank')}</p>
                    <p className="text-3xl font-bold tabular-nums">{money(totalBank)}</p>
                  </div>
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.total')}</p>
                    <p className="text-3xl font-bold tabular-nums">{money(total)}</p>
                  </div>
                </div>

                <div className="mt-6">
                  <h3 className="mb-3 font-medium">{t('cash.accounts')}</h3>
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>{t('cash.accountName')}</TableHead>
                        <TableHead>{t('cash.accountType')}</TableHead>
                        <TableHead className="text-end">{t('cash.currentBalance')}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {accounts.map((account) => (
                        <TableRow key={account.cashAccountID}>
                          <TableCell>{localizedText(i18n.language, account.name, account.nameAr)}</TableCell>
                          <TableCell>{t(`cash.accountTypes.${account.type.toLowerCase()}`)}</TableCell>
                          <TableCell className="text-end tabular-nums">{money(account.currentBalance)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </div>
              </CardContent>
            </Card>
          )}
        </div>
      )}

      <EntityFormDialog
        open={accountDialogOpen}
        onOpenChange={setAccountDialogOpen}
        title={editingAccount ? t('cash.editAccount') : t('cash.newAccount')}
        fields={accountFields}
        initialValues={
          editingAccount
            ? {
                name: editingAccount.name,
                nameAr: editingAccount.nameAr ?? '',
                type: editingAccount.type,
                openingBalance: editingAccount.openingBalance,
                isActive: editingAccount.isActive,
              }
            : { name: '', nameAr: '', type: 'Cash', openingBalance: 0, isActive: true }
        }
        onSubmit={submitAccount}
        submitting={accountSubmitting}
        error={accountError}
      />

      <EntityFormDialog
        open={transferOpen}
        onOpenChange={setTransferOpen}
        title={t('cash.transfer')}
        fields={transferFields}
        initialValues={{ fromCashAccountID: '', toCashAccountID: '', amount: 0, date: today, description: '' }}
        onSubmit={submitTransfer}
        submitting={transferSubmitting}
        error={transferError}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('cash.deleteAccount')}
        description={t('common.deleteConfirm', { name: deleteTarget?.name ?? '' })}
        loading={deleting}
        onConfirm={deleteAccount}
      />
    </div>
  );
}
