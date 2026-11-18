import { useTranslation } from 'react-i18next'
import {
  AreaChart,
  Area,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
} from 'recharts'

interface RevenueChartProps {
  data: Array<{
    period: string
    revenue: number
    cost: number
    profit: number
  }>
}

export default function RevenueChart({ data }: RevenueChartProps) {
  const { t } = useTranslation()

  return (
    <div className="card p-6">
      <h3 className="text-lg font-semibold text-gray-900 mb-4">{t('reports.revenueReport')}</h3>
      <ResponsiveContainer width="100%" height={300}>
        <AreaChart data={data}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey="period" />
          <YAxis />
          <Tooltip
            formatter={(value: number) => `$${value.toFixed(2)}`}
            contentStyle={{ direction: 'ltr' }}
          />
          <Area
            type="monotone"
            dataKey="revenue"
            stackId="1"
            stroke="#3b82f6"
            fill="#93c5fd"
            name={t('reports.revenue')}
          />
          <Area
            type="monotone"
            dataKey="cost"
            stackId="1"
            stroke="#ef4444"
            fill="#fca5a5"
            name={t('reports.cost')}
          />
          <Area
            type="monotone"
            dataKey="profit"
            stackId="1"
            stroke="#10b981"
            fill="#6ee7b7"
            name={t('reports.profit')}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  )
}