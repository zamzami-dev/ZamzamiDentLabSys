import { useTranslation } from 'react-i18next'

interface StatusBadgeProps {
  status: string
  type?: 'case' | 'invoice' | 'stock'
}

const statusColors: Record<string, string> = {
  // Case statuses
  Received: 'bg-blue-100 text-blue-800',
  InProgress: 'bg-yellow-100 text-yellow-800',
  QC: 'bg-purple-100 text-purple-800',
  Ready: 'bg-green-100 text-green-800',
  Delivered: 'bg-emerald-100 text-emerald-800',
  Cancelled: 'bg-gray-100 text-gray-800',
  Rework: 'bg-orange-100 text-orange-800',
  // Invoice statuses
  Draft: 'bg-gray-100 text-gray-800',
  Sent: 'bg-blue-100 text-blue-800',
  PartiallyPaid: 'bg-yellow-100 text-yellow-800',
  Paid: 'bg-green-100 text-green-800',
  Overdue: 'bg-red-100 text-red-800',
  // Stock statuses
  OK: 'bg-green-100 text-green-800',
  LowStock: 'bg-yellow-100 text-yellow-800',
  OutOfStock: 'bg-red-100 text-red-800',
  // Priority
  Low: 'bg-gray-100 text-gray-800',
  Normal: 'bg-blue-100 text-blue-800',
  High: 'bg-orange-100 text-orange-800',
  Urgent: 'bg-red-100 text-red-800',
}

export default function StatusBadge({ status, type = 'case' }: StatusBadgeProps) {
  const { t } = useTranslation()
  const colorClass = statusColors[status] || 'bg-gray-100 text-gray-800'

  return (
    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${colorClass}`}>
      {type === 'case' ? t(`status.${status}`) : status}
    </span>
  )
}