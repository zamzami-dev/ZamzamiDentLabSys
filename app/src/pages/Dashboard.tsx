import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { dashboardStats, monthlyData, statusBreakdown, recentActivity } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import {
  Briefcase,
  Building2,
  Stethoscope,
  Users,
  AlertTriangle,
  FileText,
  DollarSign,
  Package,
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

const statCards = [
  { key: 'totalCases', value: dashboardStats.totalCases, icon: Briefcase, color: 'text-blue-500', bg: 'bg-blue-500/10' },
  { key: 'activeCases', value: dashboardStats.activeCases, icon: Package, color: 'text-amber-500', bg: 'bg-amber-500/10' },
  { key: 'completedCases', value: dashboardStats.completedCases, icon: Briefcase, color: 'text-green-500', bg: 'bg-green-500/10' },
  { key: 'overdueCases', value: dashboardStats.overdueCases, icon: AlertTriangle, color: 'text-red-500', bg: 'bg-red-500/10' },
  { key: 'totalClinics', value: dashboardStats.totalClinics, icon: Building2, color: 'text-purple-500', bg: 'bg-purple-500/10' },
  { key: 'totalDentists', value: dashboardStats.totalDentists, icon: Stethoscope, color: 'text-cyan-500', bg: 'bg-cyan-500/10' },
  { key: 'totalPatients', value: dashboardStats.totalPatients, icon: Users, color: 'text-pink-500', bg: 'bg-pink-500/10' },
  { key: 'revenue', value: `$${dashboardStats.revenue.toLocaleString()}`, icon: DollarSign, color: 'text-emerald-500', bg: 'bg-emerald-500/10' },
  { key: 'pendingInvoices', value: dashboardStats.pendingInvoices, icon: FileText, color: 'text-orange-500', bg: 'bg-orange-500/10' },
  { key: 'lowStock', value: dashboardStats.lowStock, icon: AlertTriangle, color: 'text-rose-500', bg: 'bg-rose-500/10' },
];

export default function Dashboard() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  return (
    <div className="space-y-6">
      {/* Header */}
      <div>
        <h1 className="text-2xl font-bold">{t('dashboard.title')}</h1>
        <p className="text-muted-foreground mt-1">
          {t('dashboard.welcome')}, Admin
        </p>
      </div>

      {/* Stats Grid */}
      <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-4">
        {statCards.map((stat) => {
          const Icon = stat.icon;
          return (
            <Card key={stat.key} className="hover:shadow-md transition-shadow">
              <CardContent className="p-4">
                <div className={cn('flex items-start gap-3', isRTL ? 'flex-row-reverse' : '')}>
                  <div className={cn('p-2 rounded-lg', stat.bg)}>
                    <Icon className={cn('w-5 h-5', stat.color)} />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <p className="text-2xl font-bold">{stat.value}</p>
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

      {/* Charts Row 1 */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* Monthly Cases */}
        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.casesOverview')}</CardTitle>
          </CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={monthlyData}>
                <CartesianGrid strokeDasharray="3 3" stroke="hsl(var(--border))" />
                <XAxis dataKey="month" stroke="hsl(var(--muted-foreground))" fontSize={12} />
                <YAxis stroke="hsl(var(--muted-foreground))" fontSize={12} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'hsl(var(--card))',
                    border: '1px solid hsl(var(--border))',
                    borderRadius: '8px',
                  }}
                />
                <Bar dataKey="cases" fill="hsl(var(--primary))" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        {/* Monthly Revenue */}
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
                <YAxis stroke="hsl(var(--muted-foreground))" fontSize={12} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'hsl(var(--card))',
                    border: '1px solid hsl(var(--border))',
                    borderRadius: '8px',
                  }}
                />
                <Area
                  type="monotone"
                  dataKey="revenue"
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
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* Cases by Status */}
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
                />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        {/* Recent Activity */}
        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('dashboard.charts.recentActivity')}</CardTitle>
          </CardHeader>
          <CardContent>
            <div className="space-y-4">
              {recentActivity.map((activity) => (
                <div
                  key={activity.id}
                  className={cn(
                    'flex items-start gap-3 pb-3 border-b border-border last:border-0',
                    isRTL ? 'flex-row-reverse text-right' : ''
                  )}
                >
                  <div className={cn(
                    'w-2 h-2 rounded-full mt-2 flex-shrink-0',
                    activity.type === 'case' && 'bg-blue-500',
                    activity.type === 'invoice' && 'bg-green-500',
                    activity.type === 'payment' && 'bg-purple-500',
                    activity.type === 'inventory' && 'bg-orange-500',
                    activity.type === 'clinic' && 'bg-cyan-500',
                  )} />
                  <div className="flex-1 min-w-0">
                    <p className="text-sm font-medium">{activity.action}</p>
                    <div className={cn(
                      'flex items-center gap-2 mt-1 text-xs text-muted-foreground',
                      isRTL ? 'flex-row-reverse' : ''
                    )}>
                      <span>{activity.user}</span>
                      <span>•</span>
                      <span>{activity.time}</span>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
