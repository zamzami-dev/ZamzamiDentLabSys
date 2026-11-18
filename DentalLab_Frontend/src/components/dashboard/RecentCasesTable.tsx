import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import StatusBadge from '../common/StatusBadge'
import { CaseListItem } from '@/types'
import { format } from 'date-fns'

interface RecentCasesTableProps {
  cases: CaseListItem[]
}

export default function RecentCasesTable({ cases }: RecentCasesTableProps) {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const isRTL = i18n.language === 'ar'

  return (
    <div className="card">
      <div className="px-6 py-4 border-b border-gray-200">
        <h3 className="text-lg font-semibold text-gray-900">{t('dashboard.recentCases')}</h3>
      </div>
      <div className="overflow-x-auto">
        <table className="min-w-full divide-y divide-gray-200">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.caseNumber')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.clinic')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.status')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.priority')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.dueDate')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('cases.totalPrice')}</th>
            </tr>
          </thead>
          <tbody className="bg-white divide-y divide-gray-200">
            {cases.map((caseItem) => (
              <tr
                key={caseItem.caseID}
                onClick={() => navigate(`/cases/${caseItem.caseID}`)}
                className="hover:bg-gray-50 cursor-pointer transition-colors"
              >
                <td className="px-6 py-4 whitespace-nowrap text-sm font-medium text-dental-primary">
                  {caseItem.caseNumber}
                </td>
                <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900">{caseItem.clinicName}</td>
                <td className="px-6 py-4 whitespace-nowrap">
                  <StatusBadge status={caseItem.status} />
                </td>
                <td className="px-6 py-4 whitespace-nowrap">
                  <StatusBadge status={caseItem.priority} />
                </td>
                <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                  {format(new Date(caseItem.dueDate), 'yyyy-MM-dd')}
                </td>
                <td className="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900">
                  ${caseItem.totalPrice.toFixed(2)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}