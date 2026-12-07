import { useCallback, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { applyDocumentLanguage, isRtlLanguage } from '@/i18n';

export function useLanguage() {
  const { i18n } = useTranslation();
  const language = i18n.resolvedLanguage || i18n.language || 'en';
  const isRTL = isRtlLanguage(language);

  const setLanguage = useCallback(
    (lang: 'ar' | 'en') => {
      void i18n.changeLanguage(lang);
    },
    [i18n],
  );

  const toggleLanguage = useCallback(() => {
    void i18n.changeLanguage(isRtlLanguage(i18n.resolvedLanguage || i18n.language) ? 'en' : 'ar');
  }, [i18n]);

  useEffect(() => {
    applyDocumentLanguage(language);
  }, [language]);

  return {
    language,
    isRTL,
    toggleLanguage,
    setLanguage,
  };
}
