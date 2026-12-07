import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

import en from './locales/en.json';
import ar from './locales/ar.json';

type AppLanguage = 'ar' | 'en';

export function isRtlLanguage(language?: string): boolean {
  return (language || '').toLowerCase().startsWith('ar');
}

export function applyDocumentLanguage(language?: string): void {
  const value = (language || 'en') as AppLanguage;
  if (typeof document === 'undefined') return;
  document.documentElement.lang = value;
  document.documentElement.dir = isRtlLanguage(value) ? 'rtl' : 'ltr';
}

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      en: { translation: en },
      ar: { translation: ar },
    },
    fallbackLng: 'en',
    supportedLngs: ['ar', 'en'],
    // The app is client-rendered and the resources are already bundled, so
    // initialising synchronously lets us set lang/dir before the first paint.
    initAsync: false,
    interpolation: {
      escapeValue: false,
    },
    detection: {
      order: ['localStorage', 'navigator'],
      caches: ['localStorage'],
    },
  });

applyDocumentLanguage(i18n.resolvedLanguage || i18n.language);

i18n.on('languageChanged', (language) => applyDocumentLanguage(language));

export default i18n;
