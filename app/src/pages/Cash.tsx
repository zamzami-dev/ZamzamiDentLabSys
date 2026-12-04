import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, ArrowLeftRight, Banknote } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { cashService } from '@/api/services';
import type { CashAccountDto, CashTransactionDto, CashSummaryDto, UpdateCashAccountCommandData } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Cash() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [activeTab, setActiveTab] = useState<'accounts' | 'transactions' | 'summary'>('accounts');

  // --- Accounts tab ---
  const { data: accountsData, loading: accountsLoading, error: accountsError } = useAsyncData<CashAccountDto[]>(
    async () => (await cashService.accounts(labId, true)).sort((a, b) => a.type.localeCompare(b.type) || a.name.localeCompare(b.name)),
    [labId],
  );

  const { data: summaryData, loading: summaryLoading, error: summaryError } = useAsyncData<CashSummaryDto>(
    async () => (await cashService.summary(labId)),
    [labId],
  );

  // --- Transactions tab ---
  const { data: transactionsData, loading: transactionsLoading, error: transactionsError } = useAsyncData<CashTransactionDto[]>(
    async () => (await cashService.transactions(labId, {})).items ?? [],
    [labId],
  );

  // --- Summary derived ---
  const totalCash = summaryData?.totalCash ?? 0;
  const totalBank = summaryData?.totalBank ?? 0;
  const total = summaryData?.total ?? 0;

  const accountOptions = accountsData?.map((a) => ({
    value: a.cashAccountID,
    label: t('cash.accountTypes.' + a.type.toLowerCase()) + ' - ' + a.name,
  })) ?? [];

  // --- RTL class ---
  const rtlClass = isRTL ? 'rtl' : '';

  return (
    <div className={rtlClass}>
      <h2 className="mb-4 text-xl font-semibold">{t('cash.title')}</h2>

      {/* Summary bar */}
      <div className="grid grid-cols-2 gap-4 md:grid-cols-4 mb-6">
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.totalCash')}</p>
            <p className="text-2xl font-bold">{totalCash}</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.totalBank')}</p>
            <p className="text-2xl font-bold">{totalBank}</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="text-center">
            <p className="text-sm text-muted-foreground">{t('cash.total')}</p>
            <p className="text-2xl font-bold text-primary">{total}</p>
          </CardContent>
        </Card>
      </div>

      {/* Tabs */}
      <div className="flex gap-2 mb-4">
        <button
          onClick={() => setActiveTab('accounts')}
          className={activeTab === 'accounts' ? 'border-b-2 border-primary' : 'border-b-2 border-transparent'}
        >
          {t('nav.accounts')}
        </button>
        <button
          onClick={() => setActiveTab('transactions')}
          className={activeTab === 'transactions' ? 'border-b-2 border-primary' : 'border-b-2 border-transparent'}
        >
          {t('nav.transactions')}
        </button>
        <button
          onClick={() => setActiveTab('summary')}
          className={activeTab === 'summary' ? 'border-b-2 border-primary' : 'border-b-2 border-transparent'}
        >
          {t('nav.summary')}
        </button>
      </div>

      {/* Accounts tab */}
      {activeTab === 'accounts' && (
        <div>
          {accountsLoading ? (
            <p>{t('common.loading')}</p>
          ) : accountsError ? (
            <ErrorState message={getErrorMessage(accountsError)} />
          ) : accountsData?.length === 0 ? (
            <p>{t('cash.noAccountsYet')}</p>
          ) : (
            <Card>
              <CardContent>
                <Table>
                  <TableHead>
                    <TableRow>
                      <TableHeader>{t('cash.accountName')}</TableHeader>
                      <TableHeader>{t('cash.accountType')}</TableHeader>
                      <TableHeader>{t('cash.currentBalance')}</TableHeader>
                      <TableHeader>{t('common.actions')}</TableHeader>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {accountsData!.map((account) => (
                      <TableRow key={account.cashAccountID}>
                        <TableCell>{account.name}</TableCell>
                        <TableCell>{t('cash.accountTypes.' + account.type.toLowerCase())}</TableCell>
                        <TableCell>{account.currentBalance}</TableCell>
                        <TableCell>
                          <Button variant="link" size="small">
                            {t('common.edit')}
                          </Button>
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

      {/* Transactions tab */}
      {activeTab === 'transactions' && (
        <div>
          {transactionsLoading ? (
            <p>{t('common.loading')}</p>
          ) : transactionsError ? (
            <ErrorState message={getErrorMessage(transactionsError)} />
          ) : transactionsData?.length === 0 ? (
            <p>{t('cash.noTransactionsYet')}</p>
          ) : (
            <Card>
              <CardContent>
                <Table>
                  <TableHead>
                    <TableRow>
                      <TableHeader>{t('cash.date')}</TableHeader>
                      <TableHeader>{t('cash.account')}</TableHeader>
                      <TableHeader>{t('cash.direction')}</TableHeader>
                      <TableHeader>{t('cash.amount')}</TableHeader>
                      <TableHeader>{t('cash.category')}</TableHeader>
                      <TableHeader>{t('cash.party')}</TableHeader>
                      <TableHeader>{t('cash.reference')}</TableHeader>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {transactionsData!.map((tx) => (
                      <TableRow key={tx.cashTransactionID}>
                        <TableCell>{tx.transactionDate}</TableCell>
                        <TableCell>{tx.cashAccountName}</TableCell>
                        <TableCell>{t('cash.direction.' + tx.direction.toLowerCase())}</TableCell>
                        <TableCell>{tx.amount}</TableCell>
                        <TableCell>{t('cash.category.' + tx.category)}</TableCell>
                        <TableCell>{tx.partyName || ''}</TableCell>
                        <TableCell>{tx.reference || ''}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </div>
      )}

      {/* Summary tab */}
      {activeTab === 'summary' && (
        <div>
          {summaryLoading ? (
            <p>{t('common.loading')}</p>
          ) : summaryError ? (
            <ErrorState message={getErrorMessage(summaryError)} />
          ) : (
            <Card>
              <CardContent>
                <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.totalCash')}</p>
                    <p className="text-3xl font-bold text-primary">{totalCash}</p>
                  </div>
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.totalBank')}</p>
                    <p className="text-3xl font-bold">{totalBank}</p>
                  </div>
                  <div>
                    <p className="text-sm text-muted-foreground">{t('cash.total')}</p>
                    <p className="text-3xl font-bold text-success">{total}</p>
                  </div>
                </div>

                <div className="mt-6">
                  <h3 className="font-medium mb-3">{t('cash.accounts')}</h3>
                  <Table>
                    <TableHead>
                      <TableRow>
                        <TableHeader>{t('cash.accountName')}</TableHeader>
                        <TableHeader>{t('cash.accountType')}</TableHeader>
                        <TableHeader>{t('cash.currentBalance')}</TableHeader>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {accountsData?.map((account) => (
                        <TableRow key={account.cashAccountID}>
                          <TableCell>{account.name}</TableCell>
                          <TableCell>{t('cash.accountTypes.' + account.type.toLowerCase())}</TableCell>
                          <TableCell>{account.currentBalance}</TableCell>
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
    </div>
  );
}