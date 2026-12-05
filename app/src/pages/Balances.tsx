import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { balancesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import type {
  BalanceSummaryDto,
  CashBalanceDto,
  ClinicBalanceDto,
  CustodyBalanceDto,
  SalaryBalanceDto,
  SupplierBalanceDto,
} from '@/api/types';

const money = (value: number | undefined) => (value ?? 0).toFixed(2);

export default function Balances() {
  const { t } = useTranslation();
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
    { key: 'receivables', value: summary?.totalReceivables, color: 'text-emerald-500' },
    { key: 'payables', value: summary?.totalPayables, color: 'text-rose-500' },
    { key: 'cashOnHand', value: summary?.totalCashOnHand, color: 'text-blue-500' },
    { key: 'custodyOutstanding', value: summary?.totalCustodyOutstanding, color: 'text-amber-500' },
    { key: 'salariesDue', value: summary?.totalSalariesDue, color: 'text-orange-500' },
    { key: 'netPosition', value: summary?.netPosition, color: 'text-violet-500' },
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
              <p className={`text-xl font-bold ${card.color}`}>{money(card.value)}</p>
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
          <div className="rounded-lg border bg-card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="border-b bg-muted/50">
                <tr>
                  <th className="p-3 text-start">{t('balances.clinic')}</th>
                  <th className="p-3 text-start">{t('balances.billed')}</th>
                  <th className="p-3 text-start">{t('balances.paid')}</th>
                  <th className="p-3 text-start">{t('balances.balance')}</th>
                  <th className="p-3 text-start">{t('balances.aging.current')}</th>
                  <th className="p-3 text-start">{t('balances.aging.days31To60')}</th>
                  <th className="p-3 text-start">{t('balances.aging.days61To90')}</th>
                  <th className="p-3 text-start">{t('balances.aging.over90')}</th>
                </tr>
              </thead>
              <tbody>
                {clinics.length === 0 ? (
                  <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
                ) : clinics.map((c) => (
                  <tr key={c.clinicID} className="border-b last:border-0">
                    <td className="p-3">{c.clinicName}</td>
                    <td className="p-3">{money(c.totalBilled)}</td>
                    <td className="p-3">{money(c.totalPaid)}</td>
                    <td className="p-3 font-medium">{money(c.balance)}</td>
                    <td className="p-3">{money(c.current)}</td>
                    <td className="p-3">{money(c.days31To60)}</td>
                    <td className="p-3">{money(c.days61To90)}</td>
                    <td className="p-3">{money(c.over90)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>

        <TabsContent value="suppliers">
          <div className="rounded-lg border bg-card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="border-b bg-muted/50">
                <tr>
                  <th className="p-3 text-start">{t('balances.supplier')}</th>
                  <th className="p-3 text-start">{t('balances.purchases')}</th>
                  <th className="p-3 text-start">{t('balances.paid')}</th>
                  <th className="p-3 text-start">{t('balances.balance')}</th>
                  <th className="p-3 text-start">{t('balances.aging.current')}</th>
                  <th className="p-3 text-start">{t('balances.aging.days31To60')}</th>
                  <th className="p-3 text-start">{t('balances.aging.days61To90')}</th>
                  <th className="p-3 text-start">{t('balances.aging.over90')}</th>
                </tr>
              </thead>
              <tbody>
                {suppliers.length === 0 ? (
                  <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
                ) : suppliers.map((s) => (
                  <tr key={s.supplierID} className="border-b last:border-0">
                    <td className="p-3">{s.supplierName}</td>
                    <td className="p-3">{money(s.totalPurchases)}</td>
                    <td className="p-3">{money(s.totalPaid)}</td>
                    <td className="p-3 font-medium">{money(s.balance)}</td>
                    <td className="p-3">{money(s.current)}</td>
                    <td className="p-3">{money(s.days31To60)}</td>
                    <td className="p-3">{money(s.days61To90)}</td>
                    <td className="p-3">{money(s.over90)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>

        <TabsContent value="cash">
          <div className="rounded-lg border bg-card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="border-b bg-muted/50">
                <tr>
                  <th className="p-3 text-start">{t('cash.account')}</th>
                  <th className="p-3 text-start">{t('balances.type')}</th>
                  <th className="p-3 text-start">{t('balances.openingBalance')}</th>
                  <th className="p-3 text-start">{t('balances.currentBalance')}</th>
                </tr>
              </thead>
              <tbody>
                {cash.length === 0 ? (
                  <tr><td className="p-4 text-muted-foreground" colSpan={4}>{t('common.noData')}</td></tr>
                ) : cash.map((a) => (
                  <tr key={a.cashAccountID} className="border-b last:border-0">
                    <td className="p-3">{a.name}</td>
                    <td className="p-3">{a.type}</td>
                    <td className="p-3">{money(a.openingBalance)}</td>
                    <td className="p-3 font-medium">{money(a.currentBalance)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>

        <TabsContent value="custody">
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
                </tr>
              </thead>
              <tbody>
                {custody.length === 0 ? (
                  <tr><td className="p-4 text-muted-foreground" colSpan={8}>{t('common.noData')}</td></tr>
                ) : custody.map((c) => (
                  <tr key={c.custodyID} className="border-b last:border-0">
                    <td className="p-3 font-mono">{c.custodyNumber}</td>
                    <td className="p-3">{c.employeeName || '-'}</td>
                    <td className="p-3">{c.custodyDate}</td>
                    <td className="p-3">{money(c.amount)}</td>
                    <td className="p-3">{money(c.totalSpent)}</td>
                    <td className="p-3">{money(c.totalReturned)}</td>
                    <td className="p-3 font-medium">{money(c.remaining)}</td>
                    <td className="p-3">{t(`custody.statuses.${c.status}`)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>

        <TabsContent value="salaries">
          <div className="rounded-lg border bg-card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="border-b bg-muted/50">
                <tr>
                  <th className="p-3 text-start">{t('custody.employee')}</th>
                  <th className="p-3 text-start">{t('balances.pendingCount')}</th>
                  <th className="p-3 text-start">{t('balances.totalDue')}</th>
                </tr>
              </thead>
              <tbody>
                {salaries.length === 0 ? (
                  <tr><td className="p-4 text-muted-foreground" colSpan={3}>{t('common.noData')}</td></tr>
                ) : salaries.map((s) => (
                  <tr key={`${s.employeeType}-${s.employeeID}`} className="border-b last:border-0">
                    <td className="p-3">{s.employeeName}</td>
                    <td className="p-3">{s.pendingCount}</td>
                    <td className="p-3 font-medium">{money(s.totalDue)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>
      </Tabs>
    </div>
  );
}
