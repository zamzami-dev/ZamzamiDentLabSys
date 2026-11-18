import { NavLink, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useAppSelector, useAppDispatch } from '@/hooks/useRedux'
import { toggleSidebar } from '@/store/slices/settingsSlice'
import {
  HomeIcon,
  ClipboardDocumentListIcon,
  BuildingOfficeIcon,
  CubeIcon,
  ArchiveBoxIcon,
  DocumentTextIcon,
  ChartBarIcon,
  Cog6ToothIcon,
  ChevronLeftIcon,
  ChevronRightIcon,
  BeakerIcon,
} from '@heroicons/react/24/outline'

const navigation = [
  { name: 'dashboard', href: '/', icon: HomeIcon },
  { name: 'cases', href: '/cases', icon: ClipboardDocumentListIcon },
  { name: 'clinics', href: '/clinics', icon: BuildingOfficeIcon },
  { name: 'products', href: '/products', icon: CubeIcon },
  { name: 'inventory', href: '/inventory', icon: ArchiveBoxIcon },
  { name: 'invoices', href: '/invoices', icon: DocumentTextIcon },
  { name: 'reports', href: '/reports', icon: ChartBarIcon },
  { name: 'settings', href: '/settings', icon: Cog6ToothIcon },
]

export default function Sidebar() {
  const { t, i18n } = useTranslation()
  const { sidebarCollapsed } = useAppSelector((state) => state.settings)
  const dispatch = useAppDispatch()
  const location = useLocation()
  const isRTL = i18n.language === 'ar'

  return (
    <aside
      className={`bg-white border-r border-gray-200 flex flex-col transition-all duration-300 ${
        sidebarCollapsed ? 'w-16' : 'w-64'
      }`}
    >
      {/* Logo */}
      <div className="h-16 flex items-center justify-between px-4 border-b border-gray-200">
        {!sidebarCollapsed && (
          <div className="flex items-center gap-2">
            <BeakerIcon className="h-8 w-8 text-dental-primary" />
            <span className="font-bold text-lg text-gray-900">DentalLab</span>
          </div>
        )}
        {sidebarCollapsed && <BeakerIcon className="h-8 w-8 text-dental-primary mx-auto" />}
        <button
          onClick={() => dispatch(toggleSidebar())}
          className="p-1 rounded-md hover:bg-gray-100 text-gray-500"
        >
          {sidebarCollapsed ? (
            isRTL ? <ChevronLeftIcon className="h-5 w-5" /> : <ChevronRightIcon className="h-5 w-5" />
          ) : (
            isRTL ? <ChevronRightIcon className="h-5 w-5" /> : <ChevronLeftIcon className="h-5 w-5" />
          )}
        </button>
      </div>

      {/* Navigation */}
      <nav className="flex-1 py-4 px-2 space-y-1 overflow-y-auto">
        {navigation.map((item) => {
          const Icon = item.icon
          const isActive = location.pathname === item.href || location.pathname.startsWith(`${item.href}/`)

          return (
            <NavLink
              key={item.name}
              to={item.href}
              className={`flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-colors ${
                isActive
                  ? 'bg-dental-primary/10 text-dental-primary'
                  : 'text-gray-600 hover:bg-gray-50 hover:text-gray-900'
              }`}
              title={sidebarCollapsed ? t(`nav.${item.name}`) : undefined}
            >
              <Icon className={`h-5 w-5 flex-shrink-0 ${isActive ? 'text-dental-primary' : 'text-gray-400'}`} />
              {!sidebarCollapsed && <span>{t(`nav.${item.name}`)}</span>}
            </NavLink>
          )
        })}
      </nav>

      {/* Bottom Info */}
      {!sidebarCollapsed && (
        <div className="p-4 border-t border-gray-200">
          <div className="text-xs text-gray-500 text-center">
            DentalLab SaaS v1.0
          </div>
        </div>
      )}
    </aside>
  )
}