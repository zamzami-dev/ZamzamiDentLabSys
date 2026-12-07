import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { reportsService, balancesService } from '@/api/services';
import {
  mapDashboardStats,
  mapStatusBreakdown,
  mapMonthlyRevenue,
  mapRecentActivity,
} from '@/api/mappers';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import {
  Briefcase,
  Building2,
  Stethoscope,
  Users,
  AlertTriangle,
  FileText,
  DollarSign,
  Package,
  Banknote,
} from 'lucide-react';
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
  Legend,
  AreaChart,
  Area,
} from 'recharts';

export default function Dashboard() {
  const { t } = useTranslation();
  const { money, number, monthName, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data: report, loading, error, reload } = useAsyncData(
    async () => await reportsService.dashboard(labId),
    [labId],
  );

  const now = new Date();
  const from = new Date(now.getFullYear(), 0, 1).toISOString();
  const to = new Date(now.getFullYear(), 11, 31).toISOString();
  const { data: revenue } = useAsyncData(
    async () => await reportsService.revenue(labId, from, to, 'month'),
    [labId],
  );

  const { data: balances } = useAsyncData(
    async () => await balancesService.summary(labId),
    [labId],
  );

  if (loading) return <LoadingState />;
  if (error) return <ErrorState message={error} onRetry={reload} />;
  if (!report) return <EmptyStateFallback />;

  const stats = mapDashboardStats(report);
  const monthlyData = (revenue ? mapMonthlyRevenue(revenue) : []).map((item) => ({
    ...item,
    month: item.monthIndex != null ? monthName(item.monthIndex + 1, 'short') : item.month,
  }));
  const statusBreakdown = mapStatusBreakdown(report).map((item) => ({
    ...item,
    status: t(`cases.statuses.${item.status}`, item.status),
  }));
  const recentActivity = mapRecentActivity(report);

  const statCards = [
    { key: 'totalCases', value: stats.totalCases, icon: Briefcase, color: 'text-blue-500', bg: 'bg-blue-500/10' },
    { key: 'activeCases', value: stats.activeCases, icon: Package, color: 'text-amber-500', bg: 'bg-amber-500/10' },
    { key: 'completedCases', value: stats.completedCases, icon: Briefcase, color: 'text-green-500', bg: 'bg-green-500/10' },
    { key: 'overdueCases', value: stats.overdueCases, icon: AlertTriangle, color: 'text-red-500', bg: 'bg-red-500/10' },
    { key: 'totalClinics', value: stats.totalClinics, icon: Building2, color: 'text-purple-500', bg: 'bg-purple-500/10' },
    { key: 'totalDentists', value: stats.totalDentists, icon: Stethoscope, color: 'text-cyan-500', bg: 'bg-cyan-500/10' },
    { key: 'totalPatients', value: stats.totalPatients, icon: Users, color: 'text-pink-500', bg: 'bg-pink-500/10' },
    { key: 'revenue', value: stats.revenue, icon: DollarSign, color: 'text-emerald-500', bg: 'bg-emerald-500/10', money: true },
    { key: 'pendingInvoices', value: stats.pendingInvoices, icon: FileText, color: 'text-orange-500', bg: 'bg-orange-500/10' },
    { key: 'lowStock', value: stats.lowStock, icon: AlertTriangle, color: 'text-rose-500', bg: 'bg-rose-500/10' },
  ];

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col gap-1">
        <h1 className="text-2xl font-bold">{t('dashboard.title')}</h1>
        <p className="text-muted-foreground">
          {t('dashboard.welcome')}, {user?.fullName || user?.username || 'Admin'}
        </p>
      </div>

      {/* Stats Grid */}
      <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-5">
        {statCards.map((stat) => {
          const Icon = stat.icon;
          return (
            <Card key={stat.key} className="transition-shadow hover:shadow-md">
              <CardContent className="p-4">
                <div className="flex items-start gap-3">
                  <div className={`rounded-lg p-2 ${stat.bg}`}>
                    <Icon className={`h-5 w-5 ${stat.color}`} />
                  </div>
                  <div className="min-w-0">
                    <p className="truncate text-2xl font-bold tabular-nums">
                      {stat.money ? money(stat.value) : number(stat.value)}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      {t(`dashboard.stats.${stat.key}`)}
                    </p>
                  </div>
                </div>
              </CardContent>
            </Card>
          );
        })}
      </div>

      {/* Financial KPIs */}
      {balances && (
        <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
          {[
            { key: 'receivables', value: balances.totalReceivables, icon: DollarSign, color: 'text-emerald-500', bg: 'bg-emerald-500/10' },
            { key: 'payables', value: balances.totalPayables, icon: FileText, color: 'text-rose-500', bg: 'bg-rose-500/10' },
            { key: 'cashOnHand', value: balances.totalCashOnHand, icon: Banknote, color: 'text-blue-500', bg: 'bg-blue-500/10' },
            { key: 'custodyOutstanding', value: balances.totalCustodyOutstanding, icon: Briefcase, color: 'text-amber-500', bg: 'bg-amber-500/10' },
            { key: 'salariesDue', value: balances.totalSalariesDue, icon: Users, color: 'text-violet-500', bg: 'bg-violet-500/10' },
          ].map((stat) => {
            const Icon = stat.icon;
            return (
              <Card key={stat.key} className="transition-shadow hover:shadow-md">
                <CardContent className="p-4">
                  <div className="flex items-start gap-3">
                    <div className={`rounded-lg p-2 ${stat.bg}`}>
                      <Icon className={`h-5 w-5 ${stat.color}`} />
                    </div>
                    <div className="min-w-0">
                      <p className="truncate text-2xl font-bold tabular-nums">{money(stat.value)}</p>
                      <p className="text-xs text-muted-foreground">
                        {t(`dashboard.financial.${stat.key}`)}
                      </p>
                    </div>
                  </div>
                </CardContent>
              </Card>
            );
          })}
        </div>
      )}

      {/* Charts Row 1 */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.casesOverview')}</CardTitle>
          </CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={monthlyData}>
                <CartesianGrid strokeDasharray="3 3" stroke="hsl(var(--border))" />
                <XAxis dataKey="month" stroke="hsl(var(--muted-foreground))" fontSize={12} />
                <YAxis
                  stroke="hsl(var(--muted-foreground))"
                  fontSize={12}
                  tickFormatter={(value) => number(Number(value))}
                />
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'hsl(var(--card))',
                    border: '1px solid hsl(var(--border))',
                    borderRadius: '8px',
                  }}
                  formatter={(value) => number(Number(value))}
                />
                <Bar
                  dataKey="cases"
                  name={t('dashboard.chartLabels.cases')}
                  fill="hsl(var(--primary))"
                  radius={[4, 4, 0, 0]}
                />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.monthlyRevenue')}</CardTitle>
          </CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <AreaChart data={monthlyData}>
                <defs>
                  <linearGradient id="revenueGradient" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="hsl(var(--primary))" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="hsl(var(--primary))" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid strokeDasharray="3 3" stroke="hsl(var(--border))" />
                <XAxis dataKey="month" stroke="hsl(var(--muted-foreground))" fontSize={12} />
                <YAxis
                  stroke="hsl(var(--muted-foreground))"
                  fontSize={12}
                  tickFormatter={(value) => number(Number(value))}
                />
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'hsl(var(--card))',
                    border: '1px solid hsl(var(--border))',
                    borderRadius: '8px',
                  }}
                  formatter={(value) => money(Number(value))}
                />
                <Area
                  type="monotone"
                  dataKey="revenue"
                  name={t('dashboard.chartLabels.revenue')}
                  stroke="hsl(var(--primary))"
                  fillOpacity={1}
                  fill="url(#revenueGradient)"
                />
              </AreaChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </div>

      {/* Charts Row 2 */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.casesByStatus')}</CardTitle>
          </CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie
                  data={statusBreakdown}
                  cx="50%"
                  cy="50%"
                  innerRadius={60}
                  outerRadius={100}
                  paddingAngle={4}
                  dataKey="count"
                  nameKey="status"
                >
                  {statusBreakdown.map((entry, index) => (
                    <Cell key={`cell-${index}`} fill={entry.color} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'hsl(var(--card))',
                    border: '1px solid hsl(var(--border))',
                    borderRadius: '8px',
                  }}
                  formatter={(value) => number(Number(value))}
                />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.recentActivity')}</CardTitle>
          </CardHeader>
          <CardContent>
            <div className="space-y-4">
              {recentActivity.length === 0 && (
                <p className="text-sm text-muted-foreground">{t('common.noData')}</p>
              )}
              {recentActivity.map((activity) => {
                const params: Record<string, string | number> = { ...activity.actionParams };
                if (activity.type === 'case' && params.statusKey) {
                  params.status = t(`cases.statuses.${params.statusKey}`, String(params.status));
                }
                if (activity.type === 'inventory' && params.type) {
                  params.type = t(`dashboard.alertTypes.${params.type}`, String(params.type));
                }

                return (
                  <div
                    key={activity.id}
                    className="flex items-start gap-3 border-b border-border pb-3 last:border-0"
                  >
                    <div
                      className={`mt-2 h-2 w-2 flex-shrink-0 rounded-full ${
                        activity.type === 'case'
                          ? 'bg-blue-500'
                          : activity.type === 'invoice'
                            ? 'bg-green-500'
                            : activity.type === 'payment'
                              ? 'bg-purple-500'
                              : activity.type === 'inventory'
                                ? 'bg-orange-500'
                                : 'bg-cyan-500'
                      }`}
                    />
                    <div className="min-w-0 flex-1">
                      <p className="text-sm font-medium">
                        {t(activity.actionKey, params)}
                      </p>
                      <div className="mt-1 flex items-center gap-2 text-xs text-muted-foreground">
                        <span>{activity.user}</span>
                        <span>•</span>
                        <span>{date(activity.time)}</span>
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

function EmptyStateFallback() {
  const { t } = useTranslation();
  return <div className="py-8 text-center text-muted-foreground">{t('common.noData')}</div>;
}
