import { useTranslation } from 'react-i18next'
import { useAppSelector, useAppDispatch } from '@/hooks/useRedux'
import { setLanguage } from '@/store/slices/settingsSlice'
import { logout } from '@/store/slices/authSlice'
import {
  BellIcon,
  GlobeAltIcon,
  UserCircleIcon,
  ArrowRightOnRectangleIcon,
  SunIcon,
  MoonIcon,
} from '@heroicons/react/24/outline'
import { useState } from 'react'

export default function Header() {
  const { t, i18n } = useTranslation()
  const dispatch = useAppDispatch()
  const { user } = useAppSelector((state) => state.auth)
  const { theme } = useAppSelector((state) => state.settings)
  const [showProfile, setShowProfile] = useState(false)
  const isRTL = i18n.language === 'ar'

  const handleLanguageToggle = () => {
    const newLang = i18n.language === 'ar' ? 'en' : 'ar'
    dispatch(setLanguage(newLang))
    i18n.changeLanguage(newLang)
  }

  return (
    <header className="h-16 bg-white border-b border-gray-200 flex items-center justify-between px-4 md:px-6">
      {/* Left: Breadcrumb or Title */}
      <div className="flex items-center gap-4">
        <h1 className="text-xl font-semibold text-gray-900">
          {t('app.title')}
        </h1>
      </div>

      {/* Right: Actions */}
      <div className="flex items-center gap-3">
        {/* Language Toggle */}
        <button
          onClick={handleLanguageToggle}
          className="p-2 rounded-lg hover:bg-gray-100 text-gray-500 transition-colors"
          title={isRTL ? 'Switch to English' : 'التبديل إلى العربية'}
        >
          <GlobeAltIcon className="h-5 w-5" />
        </button>

        {/* Theme Toggle */}
        <button
          className="p-2 rounded-lg hover:bg-gray-100 text-gray-500 transition-colors"
          title={theme === 'dark' ? 'Light mode' : 'Dark mode'}
        >
          {theme === 'dark' ? <SunIcon className="h-5 w-5" /> : <MoonIcon className="h-5 w-5" />}
        </button>

        {/* Notifications */}
        <button className="p-2 rounded-lg hover:bg-gray-100 text-gray-500 relative transition-colors">
          <BellIcon className="h-5 w-5" />
          <span className="absolute top-1.5 right-1.5 h-2 w-2 bg-red-500 rounded-full" />
        </button>

        {/* Profile */}
        <div className="relative">
          <button
            onClick={() => setShowProfile(!showProfile)}
            className="flex items-center gap-2 p-2 rounded-lg hover:bg-gray-100 transition-colors"
          >
            <UserCircleIcon className="h-6 w-6 text-gray-500" />
            <span className="text-sm font-medium text-gray-700 hidden md:block">
              {user?.fullName}
            </span>
          </button>

          {showProfile && (
            <div className="absolute top-full right-0 mt-1 w-48 bg-white rounded-lg shadow-lg border border-gray-200 py-1 z-50">
              <div className="px-4 py-2 border-b border-gray-100">
                <p className="text-sm font-medium text-gray-900">{user?.fullName}</p>
                <p className="text-xs text-gray-500">{user?.role}</p>
              </div>
              <button
                onClick={() => {
                  dispatch(logout())
                  window.location.href = '/login'
                }}
                className="w-full flex items-center gap-2 px-4 py-2 text-sm text-red-600 hover:bg-red-50 transition-colors"
              >
                <ArrowRightOnRectangleIcon className="h-4 w-4" />
                {t('nav.logout')}
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  )
}