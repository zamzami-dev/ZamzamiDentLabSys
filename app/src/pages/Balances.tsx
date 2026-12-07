import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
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
import { balancesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { useFormat } from '@/hooks/useFormat';
import type {
  BalanceSummaryDto,
  CashBalanceDto,
  ClinicBalanceDto,
  CustodyBalanceDto,
  SalaryBalanceDto,
  SupplierBalanceDto,
} from '@/api/types';

const AGING_COLUMNS = ['current', 'days31To60', 'days61To90', 'over90'] as const;

export default function Balances() {
  const { t } = useTranslation();
  const { money, number, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const [summary, setSummary] = useState<BalanceSummaryDto | null>(null);
  const [clinics, setClinics] = useState<ClinicBalanceDto[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierBalanceDto[]>([]);
  const [cash, setCash] = useState<CashBalanceDto[]>([]);
  const [custody, setCustody] = useState<CustodyBalanceDto[]>([]);
  const [salaries, setSalaries] = useState<SalaryBalanceDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    const load = async () => {
      setLoading(true);
      setError(null);
      try {
        const [s, cl, su, ca, cu, sa] = await Promise.all([
          balancesService.summary(labId),
          balancesService.clinics(labId),
          balancesService.suppliers(labId),
          balancesService.cash(labId),
          balancesService.custody(labId),
          balancesService.salaries(labId),
        ]);
        if (!active) return;
        setSummary(s);
        setClinics(Array.isArray(cl) ? cl : []);
        setSuppliers(Array.isArray(su) ? su : []);
        setCash(Array.isArray(ca) ? ca : []);
        setCustody(Array.isArray(cu) ? cu : []);
        setSalaries(Array.isArray(sa) ? sa : []);
      } catch (err) {
        if (active) setError(getErrorMessage(err));
      } finally {
        if (active) setLoading(false);
      }
    };
    void load();
    return () => { active = false; };
  }, [labId]);

  const cards = [
    { key: 'receivables', value: summary?.totalReceivables, color: 'text-emerald-600' },
    { key: 'payables', value: summary?.totalPayables, color: 'text-rose-600' },
    { key: 'cashOnHand', value: summary?.totalCashOnHand, color: 'text-blue-600' },
    { key: 'custodyOutstanding', value: summary?.totalCustodyOutstanding, color: 'text-amber-600' },
    { key: 'salariesDue', value: summary?.totalSalariesDue, color: 'text-orange-600' },
    { key: 'netPosition', value: summary?.netPosition, color: 'text-violet-600' },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-2xl font-bold">{t('balances.title')}</h1>
        <p className="text-sm text-muted-foreground mt-1">{t('balances.subtitle')}</p>
      </div>

      {error && <p className="text-sm text-destructive">{error}</p>}

      <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-6">
        {cards.map((card) => (
          <Card key={card.key}>
            <CardContent className="p-4">
              <p className={`truncate text-xl font-bold tabular-nums ${card.color}`}>{money(card.value)}</p>
              <p className="text-xs text-muted-foreground">{t(`balances.cards.${card.key}`)}</p>
            </CardContent>
          </Card>
        ))}
      </div>

      <Tabs defaultValue="clinics" className="space-y-3">
        <TabsList className="flex-wrap">
          <TabsTrigger value="clinics">{t('balances.tabs.clinics')}</TabsTrigger>
          <TabsTrigger value="suppliers">{t('balances.tabs.suppliers')}</TabsTrigger>
          <TabsTrigger value="cash">{t('balances.tabs.cash')}</TabsTrigger>
          <TabsTrigger value="custody">{t('balances.tabs.custody')}</TabsTrigger>
          <TabsTrigger value="salaries">{t('balances.tabs.salaries')}</TabsTrigger>
        </TabsList>

        {loading && <p className="text-sm text-muted-foreground">{t('common.loading')}</p>}

        <TabsContent value="clinics">
          <Card>
            <CardContent className="overflow-x-auto p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('balances.clinic')}</TableHead>
                    <TableHead className="text-end">{t('balances.billed')}</TableHead>
                    <TableHead className="text-end">{t('balances.paid')}</TableHead>
                    <TableHead className="text-end">{t('balances.balance')}</TableHead>
                    {AGING_COLUMNS.map((key) => (
                      <TableHead key={key} className="text-end">{t(`balances.aging.${key}`)}</TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {clinics.length === 0 ? (
                    <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : clinics.map((c) => (
                    <TableRow key={c.clinicID}>
                      <TableCell>{c.clinicName}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.totalBilled)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.totalPaid)}</TableCell>
                      <TableCell className="text-end font-medium tabular-nums">{money(c.balance)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.current)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.days31To60)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.days61To90)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.over90)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="suppliers">
          <Card>
            <CardContent className="overflow-x-auto p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('balances.supplier')}</TableHead>
                    <TableHead className="text-end">{t('balances.purchases')}</TableHead>
                    <TableHead className="text-end">{t('balances.paid')}</TableHead>
                    <TableHead className="text-end">{t('balances.balance')}</TableHead>
                    {AGING_COLUMNS.map((key) => (
                      <TableHead key={key} className="text-end">{t(`balances.aging.${key}`)}</TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {suppliers.length === 0 ? (
                    <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : suppliers.map((s) => (
                    <TableRow key={s.supplierID}>
                      <TableCell>{s.supplierName}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.totalPurchases)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.totalPaid)}</TableCell>
                      <TableCell className="text-end font-medium tabular-nums">{money(s.balance)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.current)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.days31To60)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.days61To90)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(s.over90)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="cash">
          <Card>
            <CardContent className="overflow-x-auto p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('cash.account')}</TableHead>
                    <TableHead>{t('balances.type')}</TableHead>
                    <TableHead className="text-end">{t('balances.openingBalance')}</TableHead>
                    <TableHead className="text-end">{t('balances.currentBalance')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {cash.length === 0 ? (
                    <TableRow><TableCell colSpan={4} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : cash.map((a) => (
                    <TableRow key={a.cashAccountID}>
                      <TableCell>{a.name}</TableCell>
                      <TableCell>{t(`cash.accountTypes.${a.type.toLowerCase()}`, a.type)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(a.openingBalance)}</TableCell>
                      <TableCell className="text-end font-medium tabular-nums">{money(a.currentBalance)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="custody">
          <Card>
            <CardContent className="overflow-x-auto p-0">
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
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {custody.length === 0 ? (
                    <TableRow><TableCell colSpan={8} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : custody.map((c) => (
                    <TableRow key={c.custodyID}>
                      <TableCell className="font-mono">{c.custodyNumber}</TableCell>
                      <TableCell>{c.employeeName || '—'}</TableCell>
                      <TableCell className="tabular-nums">{date(c.custodyDate)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.amount)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.totalSpent)}</TableCell>
                      <TableCell className="text-end tabular-nums">{money(c.totalReturned)}</TableCell>
                      <TableCell className="text-end font-medium tabular-nums">{money(c.remaining)}</TableCell>
                      <TableCell>{t(`custody.statuses.${c.status}`, c.status)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="salaries">
          <Card>
            <CardContent className="overflow-x-auto p-0">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>{t('custody.employee')}</TableHead>
                    <TableHead className="text-end">{t('balances.pendingCount')}</TableHead>
                    <TableHead className="text-end">{t('balances.totalDue')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {salaries.length === 0 ? (
                    <TableRow><TableCell colSpan={3} className="p-4 text-muted-foreground">{t('common.noData')}</TableCell></TableRow>
                  ) : salaries.map((s) => (
                    <TableRow key={`${s.employeeType}-${s.employeeID}`}>
                      <TableCell>{s.employeeName}</TableCell>
                      <TableCell className="text-end tabular-nums">{number(s.pendingCount)}</TableCell>
                      <TableCell className="text-end font-medium tabular-nums">{money(s.totalDue)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}
