import { useTranslation } from 'react-i18next'
import { useAppSelector, useAppDispatch } from '@/hooks/useRedux'
import { setLanguage, toggleTheme, toggleNotifications } from '@/store/slices/settingsSlice'
import { GlobeAltIcon, SunIcon, MoonIcon, BellIcon, BellSlashIcon } from '@heroicons/react/24/outline'

export default function Settings() {
  const { t, i18n } = useTranslation()
  const dispatch = useAppDispatch()
  const { language, theme, notificationsEnabled } = useAppSelector((state) => state.settings)

  const handleLanguageChange = (lang: string) => {
    dispatch(setLanguage(lang))
    i18n.changeLanguage(lang)
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr'
    document.documentElement.lang = lang
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">{t('settings.title')}</h1>
        <p className="text-gray-500 mt-1">Manage your preferences</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="card p-6">
          <div className="flex items-center gap-3 mb-4">
            <GlobeAltIcon className="h-6 w-6 text-dental-primary" />
            <h3 className="text-lg font-semibold text-gray-900">{t('settings.language')}</h3>
          </div>
          <div className="space-y-3">
            <button
              onClick={() => handleLanguageChange('en')}
              className={`w-full flex items-center justify-between p-3 rounded-lg border transition-colors ${
                language === 'en' ? 'border-dental-primary bg-dental-primary/5' : 'border-gray-200 hover:bg-gray-50'
              }`}
            >
              <span className="font-medium">{t('settings.english')}</span>
              {language === 'en' && <span className="text-dental-primary">✓</span>}
            </button>
            <button
              onClick={() => handleLanguageChange('ar')}
              className={`w-full flex items-center justify-between p-3 rounded-lg border transition-colors ${
                language === 'ar' ? 'border-dental-primary bg-dental-primary/5' : 'border-gray-200 hover:bg-gray-50'
              }`}
            >
              <span className="font-medium">{t('settings.arabic')}</span>
              {language === 'ar' && <span className="text-dental-primary">✓</span>}
            </button>
          </div>
        </div>

        <div className="card p-6">
          <div className="flex items-center gap-3 mb-4">
            {theme === 'dark' ? (
              <MoonIcon className="h-6 w-6 text-dental-primary" />
            ) : (
              <SunIcon className="h-6 w-6 text-dental-primary" />
            )}
            <h3 className="text-lg font-semibold text-gray-900">{t('settings.theme')}</h3>
          </div>
          <button
            onClick={() => dispatch(toggleTheme())}
            className="w-full flex items-center justify-between p-3 rounded-lg border border-gray-200 hover:bg-gray-50 transition-colors"
          >
            <span>{theme === 'dark' ? t('settings.dark') : t('settings.light')}</span>
            {theme === 'dark' ? <MoonIcon className="h-5 w-5" /> : <SunIcon className="h-5 w-5" />}
          </button>
        </div>

        <div className="card p-6">
          <div className="flex items-center gap-3 mb-4">
            {notificationsEnabled ? (
              <BellIcon className="h-6 w-6 text-dental-primary" />
            ) : (
              <BellSlashIcon className="h-6 w-6 text-gray-400" />
            )}
            <h3 className="text-lg font-semibold text-gray-900">{t('settings.notifications')}</h3>
          </div>
          <button
            onClick={() => dispatch(toggleNotifications())}
            className={`w-full flex items-center justify-between p-3 rounded-lg border transition-colors ${
              notificationsEnabled ? 'border-dental-primary bg-dental-primary/5' : 'border-gray-200 hover:bg-gray-50'
            }`}
          >
            <span>{notificationsEnabled ? 'Enabled' : 'Disabled'}</span>
            <span className={`w-10 h-6 rounded-full relative transition-colors ${
              notificationsEnabled ? 'bg-dental-primary' : 'bg-gray-300'
            }`}>
              <span className={`absolute top-1 w-4 h-4 rounded-full bg-white transition-transform ${
                notificationsEnabled ? 'left-5' : 'left-1'
              }`} />
            </span>
          </button>
        </div>
      </div>
    </div>
  )
}