import { useState, useEffect, useMemo, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useLanguage } from '@/hooks/useLanguage';
import { useCurrency } from '@/contexts/CurrencyContext';
import { SUPPORTED_CURRENCIES, DEFAULT_CURRENCY } from '@/lib/format';
import { useAuth } from '@/auth/AuthContext';
import { isAdmin } from '@/auth/access';
import { useAsyncData } from '@/hooks/useAsyncData';
import { labsService, authService, notificationsService } from '@/api/services';
import type { NotificationPreferenceDto } from '@/api/types';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { validateField, type FieldDef } from '@/components/common/EntityFormDialog';
import { getErrorMessage } from '@/api/client';
import { Globe, Building2, Bell, Shield, Printer, Upload, Trash2 } from 'lucide-react';
import { usePrintSettings } from '@/features/printing/printSettings';
import { buildPrintHtml } from '@/features/printing/buildPrintHtml';
import { resolveAssetUrl } from '@/features/printing/utils';
import type { PrintSettings } from '@/features/printing/types';

const NOTIFICATION_TYPE_VALUES: Record<string, number> = {
  CaseReady: 1,
  CaseDue: 2,
  StockLow: 3,
  ReworkRequest: 4,
  PaymentReceived: 5,
  InvoiceOverdue: 6,
  SystemAlert: 7,
  CaseAssigned: 8,
  NewCaseRequest: 14,
};

export default function Settings() {
  const { t, i18n } = useTranslation();
  const { language, isRTL, setLanguage } = useLanguage();
  const { setCurrency } = useCurrency();
  const { user } = useAuth();
  const printSettingsCtx = usePrintSettings();
  // General/printing/language/notifications are lab-wide administration tabs.
  // Everyone else only gets the security tab to change their own password.
  const admin = isAdmin(user);

  const { data: lab, loading, error, reload } = useAsyncData(
    async () => (admin ? await labsService.current() : null),
    [admin],
  );

  const [labForm, setLabForm] = useState({
    labName: '',
    labNameAr: '',
    ownerName: '',
    ownerNameAr: '',
    phone: '',
    email: '',
    address: '',
    addressAr: '',
    country: '',
    countryAr: '',
    city: '',
    cityAr: '',
    currency: DEFAULT_CURRENCY,
    trialSlaDays: 3,
    printHeaderText: '',
    printHeaderTextAr: '',
    printFooterText: '',
    printFooterTextAr: '',
    printShowLogo: true,
    printShowLabName: true,
    printShowAddress: true,
    printShowPhone: true,
    printShowEmail: true,
    printShowDate: true,
    printShowUserName: true,
    printShowPageNumbers: true,
    printPaperSize: 'A4',
    printOrientation: 'Portrait',
  });
  const [labSaving, setLabSaving] = useState(false);
  const [labError, setLabError] = useState<string | null>(null);
  const [labSuccess, setLabSuccess] = useState(false);
  const [labFieldErrors, setLabFieldErrors] = useState<Record<string, string>>({});
  const [logoUploading, setLogoUploading] = useState(false);
  const [logoError, setLogoError] = useState<string | null>(null);
  const [logoSuccess, setLogoSuccess] = useState(false);
  const logoInputRef = useRef<HTMLInputElement>(null);

  const MAX_LOGO_BYTES = 5 * 1024 * 1024;
  const ALLOWED_LOGO_TYPES = ['image/png', 'image/jpeg', 'image/jpg', 'image/pjpeg', 'image/webp'];

  const labFields: FieldDef[] = [
    { name: 'labName', label: t('settings.labName'), required: true, minLength: 2, maxLength: 150 },
    { name: 'labNameAr', label: t('settings.labNameAr'), maxLength: 150 },
    { name: 'ownerName', label: t('settings.ownerName'), required: true, minLength: 2, maxLength: 150 },
    { name: 'ownerNameAr', label: t('settings.ownerNameAr'), maxLength: 150 },
    { name: 'phone', label: t('settings.phone'), phone: true },
    { name: 'email', label: t('settings.email'), email: true },
    { name: 'address', label: t('settings.address'), maxLength: 250 },
    { name: 'addressAr', label: t('settings.addressAr'), maxLength: 250 },
    { name: 'city', label: t('settings.city'), maxLength: 100 },
    { name: 'cityAr', label: t('settings.cityAr'), maxLength: 100 },
    { name: 'country', label: t('settings.country'), maxLength: 100 },
    { name: 'countryAr', label: t('settings.countryAr'), maxLength: 100 },
  ];

  const labValue = (name: string) => labForm[name as keyof typeof labForm];

  useEffect(() => {
    if (lab) {
      setLabForm({
        labName: lab.labName ?? '',
        labNameAr: lab.labNameAr ?? '',
        ownerName: lab.ownerName ?? '',
        ownerNameAr: lab.ownerNameAr ?? '',
        phone: lab.phone ?? '',
        email: lab.email ?? '',
        address: lab.address ?? '',
        addressAr: lab.addressAr ?? '',
        country: lab.country ?? '',
        countryAr: lab.countryAr ?? '',
        city: lab.city ?? '',
        cityAr: lab.cityAr ?? '',
        currency: lab.currency || DEFAULT_CURRENCY,
        trialSlaDays: lab.trialSlaDays ?? 3,
        printHeaderText: lab.printHeaderText ?? '',
        printHeaderTextAr: lab.printHeaderTextAr ?? '',
        printFooterText: lab.printFooterText ?? '',
        printFooterTextAr: lab.printFooterTextAr ?? '',
        printShowLogo: lab.printShowLogo ?? true,
        printShowLabName: lab.printShowLabName ?? true,
        printShowAddress: lab.printShowAddress ?? true,
        printShowPhone: lab.printShowPhone ?? true,
        printShowEmail: lab.printShowEmail ?? true,
        printShowDate: lab.printShowDate ?? true,
        printShowUserName: lab.printShowUserName ?? true,
        printShowPageNumbers: lab.printShowPageNumbers ?? true,
        printPaperSize: lab.printPaperSize || 'A4',
        printOrientation: lab.printOrientation || 'Portrait',
      });
    }
  }, [lab]);

  // password change
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [pwSaving, setPwSaving] = useState(false);
  const [pwError, setPwError] = useState<string | null>(null);
  const [pwSuccess, setPwSuccess] = useState(false);
  const [pwFieldErrors, setPwFieldErrors] = useState<Record<string, string>>({});

  // notification preferences
  const [preferences, setPreferences] = useState<NotificationPreferenceDto[]>([]);
  const [prefsLoading, setPrefsLoading] = useState(true);
  const [prefsSaving, setPrefsSaving] = useState(false);
  const [prefsError, setPrefsError] = useState<string | null>(null);
  const [prefsSuccess, setPrefsSuccess] = useState(false);

  useEffect(() => {
    if (!admin) {
      setPrefsLoading(false);
      return;
    }
    let cancelled = false;
    setPrefsLoading(true);
    notificationsService.preferences()
      .then((items) => { if (!cancelled) setPreferences(items); })
      .catch((err) => { if (!cancelled) setPrefsError(getErrorMessage(err)); })
      .finally(() => { if (!cancelled) setPrefsLoading(false); });
    return () => { cancelled = true; };
  }, [admin]);

  const togglePreference = (type: string, key: 'inAppEnabled' | 'emailEnabled', value: boolean) => {
    setPreferences((current) => current.map((item) =>
      item.type === type ? { ...item, [key]: value } : item));
    setPrefsSuccess(false);
  };

  const savePreferences = async () => {
    setPrefsSaving(true);
    setPrefsError(null);
    setPrefsSuccess(false);
    try {
      const payload = preferences.map((item) => ({
        type: NOTIFICATION_TYPE_VALUES[item.type] ?? 7,
        inAppEnabled: item.inAppEnabled,
        emailEnabled: item.emailEnabled,
      }));
      const updated = await notificationsService.updatePreferences(payload);
      setPreferences(updated);
      setPrefsSuccess(true);
    } catch (err) {
      setPrefsError(getErrorMessage(err));
    } finally {
      setPrefsSaving(false);
    }
  };

  const handleLabSave = async () => {
    const nextErrors: Record<string, string> = {};
    for (const field of labFields) {
      const message = validateField(field, labValue(field.name), labForm, t);
      if (message) nextErrors[field.name] = message;
    }
    setLabFieldErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      const first = labFields.find((field) => nextErrors[field.name]);
      if (first) document.getElementById(`lab-${first.name}`)?.focus();
      return;
    }

    setLabSaving(true);
    setLabError(null);
    setLabSuccess(false);
    try {
      await labsService.updateCurrent(labForm);
      setCurrency(labForm.currency);
      setLabSuccess(true);
      await reload();
      await printSettingsCtx.refresh();
    } catch (err) {
      setLabError(getErrorMessage(err));
    } finally {
      setLabSaving(false);
    }
  };

  const handleLogoUpload = async (file: File | null) => {
    if (!file) return;
    setLogoError(null);
    setLogoSuccess(false);

    if (!ALLOWED_LOGO_TYPES.includes(file.type.toLowerCase())) {
      setLogoError(t('settings.print.logoTypeError'));
      return;
    }
    if (file.size > MAX_LOGO_BYTES) {
      setLogoError(t('settings.print.logoSizeError'));
      return;
    }

    setLogoUploading(true);
    try {
      const updated = await labsService.uploadLogo(file);
      printSettingsCtx.setFromDto(updated);
      await reload();
      setLogoSuccess(true);
    } catch (err) {
      setLogoError(getErrorMessage(err));
    } finally {
      setLogoUploading(false);
    }
  };

  const handleLogoDelete = async () => {
    setLogoUploading(true);
    setLogoError(null);
    setLogoSuccess(false);
    try {
      const updated = await labsService.deleteLogo();
      printSettingsCtx.setFromDto(updated);
      await reload();
    } catch (err) {
      setLogoError(getErrorMessage(err));
    } finally {
      setLogoUploading(false);
    }
  };

  const previewSettings: PrintSettings = useMemo(
    () => ({
      labName: labForm.labName,
      labNameAr: labForm.labNameAr,
      ownerName: labForm.ownerName,
      ownerNameAr: labForm.ownerNameAr,
      logoURL: lab?.logoURL ?? null,
      address: labForm.address,
      addressAr: labForm.addressAr,
      city: labForm.city,
      cityAr: labForm.cityAr,
      country: labForm.country,
      countryAr: labForm.countryAr,
      phone: labForm.phone,
      email: labForm.email,
      printHeaderText: labForm.printHeaderText,
      printHeaderTextAr: labForm.printHeaderTextAr,
      printFooterText: labForm.printFooterText,
      printFooterTextAr: labForm.printFooterTextAr,
      printShowLogo: labForm.printShowLogo,
      printShowLabName: labForm.printShowLabName,
      printShowAddress: labForm.printShowAddress,
      printShowPhone: labForm.printShowPhone,
      printShowEmail: labForm.printShowEmail,
      printShowDate: labForm.printShowDate,
      printShowUserName: labForm.printShowUserName,
      printShowPageNumbers: labForm.printShowPageNumbers,
      printPaperSize: (labForm.printPaperSize as PrintSettings['printPaperSize']) || 'A4',
      printOrientation: (labForm.printOrientation as PrintSettings['printOrientation']) || 'Portrait',
    }),
    [labForm, lab],
  );

  const previewHtml = useMemo(
    () =>
      buildPrintHtml(
        {
          title: t('settings.print.previewTitle'),
          subtitle: t('settings.print.previewSubtitle'),
          meta: [
            { label: t('common.invoice'), value: 'INV-1001' },
            { label: t('common.date'), value: new Date().toISOString().slice(0, 10) },
            { label: t('common.amount'), value: '1,250.00' },
          ],
          sections: [
            {
              columns: [
                { key: 'item', label: t('common.description') },
                { key: 'qty', label: t('common.quantity'), align: 'center' },
                { key: 'total', label: t('common.amount'), align: 'end' },
              ],
              rows: [
                { item: t('settings.print.previewRow1'), qty: '2', total: '500.00' },
                { item: t('settings.print.previewRow2'), qty: '1', total: '750.00' },
              ],
              totals: [{ label: t('settings.print.previewTotal'), value: '1,250.00', bold: true }],
            },
          ],
        },
        { settings: previewSettings, language: i18n.language || 'ar', userName: user?.fullName },
        { previewMode: true },
      ),
    [previewSettings, i18n.language, t, user?.fullName],
  );

  const handlePasswordChange = async () => {
    setPwError(null);
    setPwSuccess(false);

    const nextErrors: Record<string, string> = {};
    if (!currentPassword) {
      nextErrors.currentPassword = t('validation.required', { field: t('settings.currentPassword') });
    }
    if (!newPassword) {
      nextErrors.newPassword = t('validation.required', { field: t('settings.newPassword') });
    } else if (newPassword.length < 6) {
      nextErrors.newPassword = t('validation.minLength', { field: t('settings.newPassword'), min: 6 });
    }
    if (!confirmPassword) {
      nextErrors.confirmPassword = t('validation.required', { field: t('settings.confirmPassword') });
    } else if (newPassword !== confirmPassword) {
      nextErrors.confirmPassword = t('validation.passwordMismatch');
    }
    setPwFieldErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      const first = ['currentPassword', 'newPassword', 'confirmPassword'].find((name) => nextErrors[name]);
      if (first) document.getElementById(first)?.focus();
      return;
    }

    setPwSaving(true);
    try {
      await authService.changePassword({
        userID: user?.userID ?? 0,
        currentPassword,
        newPassword,
      });
      setPwSuccess(true);
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    } catch (err) {
      setPwError(getErrorMessage(err));
    } finally {
      setPwSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">{admin ? t('nav.settings') : t('settings.tabs.security')}</h1>

      {admin && loading && <LoadingState />}
      {admin && error && <ErrorState message={error} onRetry={reload} />}

      <Tabs defaultValue={admin ? 'general' : 'security'}>
        <TabsList className="mb-4">
          {admin && (
            <>
              <TabsTrigger value="general" className="gap-2"><Building2 className="w-4 h-4" /> {t('settings.tabs.general')}</TabsTrigger>
              <TabsTrigger value="printing" className="gap-2"><Printer className="w-4 h-4" /> {t('settings.tabs.printing')}</TabsTrigger>
              <TabsTrigger value="language" className="gap-2"><Globe className="w-4 h-4" /> {t('settings.tabs.language')}</TabsTrigger>
              <TabsTrigger value="notifications" className="gap-2"><Bell className="w-4 h-4" /> {t('settings.tabs.notifications')}</TabsTrigger>
            </>
          )}
          <TabsTrigger value="security" className="gap-2"><Shield className="w-4 h-4" /> {t('settings.tabs.security')}</TabsTrigger>
        </TabsList>

        <TabsContent value="general">
          <Card>
            <CardHeader><CardTitle className="text-base">{t('settings.labInfo')}</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              {labError && (
                <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                  {labError}
                </div>
              )}
              {labSuccess && (
                <div className="rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700">
                  {t('settings.saved')}
                </div>
              )}
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="lab-labName">{t('settings.labName')}</Label>
                  <Input
                    id="lab-labName"
                    value={labForm.labName}
                    onChange={(e) => setLabForm({ ...labForm, labName: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.labName)}
                    aria-describedby={labFieldErrors.labName ? 'lab-labName-error' : undefined}
                  />
                  {labFieldErrors.labName && (
                    <p id="lab-labName-error" className="text-xs text-destructive">{labFieldErrors.labName}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-labNameAr">{t('settings.labNameAr')}</Label>
                  <Input
                    id="lab-labNameAr"
                    dir="rtl"
                    value={labForm.labNameAr}
                    onChange={(e) => setLabForm({ ...labForm, labNameAr: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.labNameAr)}
                    aria-describedby={labFieldErrors.labNameAr ? 'lab-labNameAr-error' : undefined}
                  />
                  {labFieldErrors.labNameAr && (
                    <p id="lab-labNameAr-error" className="text-xs text-destructive">{labFieldErrors.labNameAr}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-ownerName">{t('settings.ownerName')}</Label>
                  <Input
                    id="lab-ownerName"
                    value={labForm.ownerName}
                    onChange={(e) => setLabForm({ ...labForm, ownerName: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.ownerName)}
                    aria-describedby={labFieldErrors.ownerName ? 'lab-ownerName-error' : undefined}
                  />
                  {labFieldErrors.ownerName && (
                    <p id="lab-ownerName-error" className="text-xs text-destructive">{labFieldErrors.ownerName}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-ownerNameAr">{t('settings.ownerNameAr')}</Label>
                  <Input
                    id="lab-ownerNameAr"
                    dir="rtl"
                    value={labForm.ownerNameAr}
                    onChange={(e) => setLabForm({ ...labForm, ownerNameAr: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.ownerNameAr)}
                    aria-describedby={labFieldErrors.ownerNameAr ? 'lab-ownerNameAr-error' : undefined}
                  />
                  {labFieldErrors.ownerNameAr && (
                    <p id="lab-ownerNameAr-error" className="text-xs text-destructive">{labFieldErrors.ownerNameAr}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-phone">{t('settings.phone')}</Label>
                  <Input
                    id="lab-phone"
                    value={labForm.phone}
                    onChange={(e) => setLabForm({ ...labForm, phone: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.phone)}
                    aria-describedby={labFieldErrors.phone ? 'lab-phone-error' : undefined}
                  />
                  {labFieldErrors.phone && (
                    <p id="lab-phone-error" className="text-xs text-destructive">{labFieldErrors.phone}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-email">{t('settings.email')}</Label>
                  <Input
                    id="lab-email"
                    value={labForm.email}
                    onChange={(e) => setLabForm({ ...labForm, email: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.email)}
                    aria-describedby={labFieldErrors.email ? 'lab-email-error' : undefined}
                  />
                  {labFieldErrors.email && (
                    <p id="lab-email-error" className="text-xs text-destructive">{labFieldErrors.email}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-address">{t('settings.address')}</Label>
                  <Input
                    id="lab-address"
                    value={labForm.address}
                    onChange={(e) => setLabForm({ ...labForm, address: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.address)}
                    aria-describedby={labFieldErrors.address ? 'lab-address-error' : undefined}
                  />
                  {labFieldErrors.address && (
                    <p id="lab-address-error" className="text-xs text-destructive">{labFieldErrors.address}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-addressAr">{t('settings.addressAr')}</Label>
                  <Input
                    id="lab-addressAr"
                    dir="rtl"
                    value={labForm.addressAr}
                    onChange={(e) => setLabForm({ ...labForm, addressAr: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.addressAr)}
                    aria-describedby={labFieldErrors.addressAr ? 'lab-addressAr-error' : undefined}
                  />
                  {labFieldErrors.addressAr && (
                    <p id="lab-addressAr-error" className="text-xs text-destructive">{labFieldErrors.addressAr}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-city">{t('settings.city')}</Label>
                  <Input
                    id="lab-city"
                    value={labForm.city}
                    onChange={(e) => setLabForm({ ...labForm, city: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.city)}
                    aria-describedby={labFieldErrors.city ? 'lab-city-error' : undefined}
                  />
                  {labFieldErrors.city && (
                    <p id="lab-city-error" className="text-xs text-destructive">{labFieldErrors.city}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-cityAr">{t('settings.cityAr')}</Label>
                  <Input
                    id="lab-cityAr"
                    dir="rtl"
                    value={labForm.cityAr}
                    onChange={(e) => setLabForm({ ...labForm, cityAr: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.cityAr)}
                    aria-describedby={labFieldErrors.cityAr ? 'lab-cityAr-error' : undefined}
                  />
                  {labFieldErrors.cityAr && (
                    <p id="lab-cityAr-error" className="text-xs text-destructive">{labFieldErrors.cityAr}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-country">{t('settings.country')}</Label>
                  <Input
                    id="lab-country"
                    value={labForm.country}
                    onChange={(e) => setLabForm({ ...labForm, country: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.country)}
                    aria-describedby={labFieldErrors.country ? 'lab-country-error' : undefined}
                  />
                  {labFieldErrors.country && (
                    <p id="lab-country-error" className="text-xs text-destructive">{labFieldErrors.country}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-countryAr">{t('settings.countryAr')}</Label>
                  <Input
                    id="lab-countryAr"
                    dir="rtl"
                    value={labForm.countryAr}
                    onChange={(e) => setLabForm({ ...labForm, countryAr: e.target.value })}
                    aria-invalid={Boolean(labFieldErrors.countryAr)}
                    aria-describedby={labFieldErrors.countryAr ? 'lab-countryAr-error' : undefined}
                  />
                  {labFieldErrors.countryAr && (
                    <p id="lab-countryAr-error" className="text-xs text-destructive">{labFieldErrors.countryAr}</p>
                  )}
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-currency">{t('common.currency')}</Label>
                  <select
                    id="lab-currency"
                    value={labForm.currency}
                    onChange={(e) => setLabForm({ ...labForm, currency: e.target.value })}
                    className="h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                  >
                    {SUPPORTED_CURRENCIES.map((item) => (
                      <option key={item.code} value={item.code}>
                        {item.code} — {language === 'ar' ? item.ar : item.en}
                      </option>
                    ))}
                  </select>
                  <p className="text-xs text-muted-foreground">{t('settings.currencyHint')}</p>
                </div>
                <div className="space-y-2">
                  <Label htmlFor="lab-trialSlaDays">{t('settings.trialSlaDays')}</Label>
                  <Input
                    id="lab-trialSlaDays"
                    type="number"
                    min={1}
                    max={60}
                    value={labForm.trialSlaDays}
                    onChange={(e) => setLabForm({
                      ...labForm,
                      trialSlaDays: e.target.value === '' ? 3 : Number(e.target.value),
                    })}
                  />
                  <p className="text-xs text-muted-foreground">{t('settings.trialSlaDaysHint')}</p>
                </div>
              </div>
              <div className="flex justify-end">
                <Button onClick={handleLabSave} disabled={labSaving}>
                  {labSaving ? t('common.saving') : t('common.save')}
                </Button>
              </div>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="printing">
          <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
            <Card className="xl:col-span-2">
              <CardHeader><CardTitle className="text-base">{t('settings.print.title')}</CardTitle></CardHeader>
              <CardContent className="space-y-5">
                {logoError && (
                  <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                    {logoError}
                  </div>
                )}
                {logoSuccess && (
                  <div className="rounded-md border border-emerald-500/40 bg-emerald-500/10 px-3 py-2 text-sm text-emerald-700 dark:text-emerald-400">
                    {t('settings.print.logoUploaded')}
                  </div>
                )}

                {/* Logo */}
                <div className="space-y-2">
                  <Label>{t('settings.print.logo')}</Label>
                  <div className="flex flex-wrap items-center gap-3">
                    <div className="flex h-16 w-28 items-center justify-center rounded-md border bg-muted/40 overflow-hidden">
                      {lab?.logoURL ? (
                        <img
                          src={resolveAssetUrl(lab.logoURL) ?? lab.logoURL}
                          alt="Logo"
                          className="max-h-16 max-w-full object-contain"
                        />
                      ) : (
                        <Printer className="h-6 w-6 text-muted-foreground" />
                      )}
                    </div>
                    <input
                      ref={logoInputRef}
                      type="file"
                      accept="image/png,image/jpeg,image/webp"
                      className="hidden"
                      disabled={logoUploading}
                      onChange={(e) => {
                        void handleLogoUpload(e.target.files?.[0] ?? null);
                        e.target.value = '';
                      }}
                    />
                    <Button
                      variant="outline"
                      size="sm"
                      className="gap-2"
                      disabled={logoUploading}
                      onClick={() => logoInputRef.current?.click()}
                    >
                      <Upload className="w-4 h-4" />
                      {logoUploading ? t('common.saving') : t('settings.print.uploadLogo')}
                    </Button>
                    {lab?.logoURL && (
                      <Button
                        variant="outline"
                        size="sm"
                        className="gap-2 text-destructive"
                        disabled={logoUploading}
                        onClick={() => void handleLogoDelete()}
                      >
                        <Trash2 className="w-4 h-4" />
                        {t('common.delete')}
                      </Button>
                    )}
                  </div>
                  <p className="text-xs text-muted-foreground">{t('settings.print.logoHint')}</p>
                </div>

                {/* Header / footer text */}
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="print-header-text">{t('settings.print.headerText')}</Label>
                    <Input
                      id="print-header-text"
                      maxLength={500}
                      value={labForm.printHeaderText}
                      onChange={(e) => setLabForm({ ...labForm, printHeaderText: e.target.value })}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="print-header-text-ar">{t('settings.print.headerTextAr')}</Label>
                    <Input
                      id="print-header-text-ar"
                      dir="rtl"
                      maxLength={500}
                      value={labForm.printHeaderTextAr}
                      onChange={(e) => setLabForm({ ...labForm, printHeaderTextAr: e.target.value })}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="print-footer-text">{t('settings.print.footerText')}</Label>
                    <Input
                      id="print-footer-text"
                      maxLength={500}
                      value={labForm.printFooterText}
                      onChange={(e) => setLabForm({ ...labForm, printFooterText: e.target.value })}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="print-footer-text-ar">{t('settings.print.footerTextAr')}</Label>
                    <Input
                      id="print-footer-text-ar"
                      dir="rtl"
                      maxLength={500}
                      value={labForm.printFooterTextAr}
                      onChange={(e) => setLabForm({ ...labForm, printFooterTextAr: e.target.value })}
                    />
                  </div>
                </div>

                {/* Visibility toggles */}
                <div className="space-y-3">
                  <Label>{t('settings.print.elements')}</Label>
                  <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-x-6 gap-y-3">
                    {(
                      [
                        ['printShowLogo', 'showLogo'],
                        ['printShowLabName', 'showLabName'],
                        ['printShowAddress', 'showAddress'],
                        ['printShowPhone', 'showPhone'],
                        ['printShowEmail', 'showEmail'],
                        ['printShowDate', 'showDate'],
                        ['printShowUserName', 'showUserName'],
                        ['printShowPageNumbers', 'showPageNumbers'],
                      ] as const
                    ).map(([field, labelKey]) => (
                      <div key={field} className="flex items-center justify-between gap-3 rounded-md border px-3 py-2">
                        <span className="text-sm">{t(`settings.print.${labelKey}`)}</span>
                        <Switch
                          checked={labForm[field]}
                          onCheckedChange={(checked) => setLabForm({ ...labForm, [field]: checked })}
                        />
                      </div>
                    ))}
                  </div>
                </div>

                {/* Page setup */}
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="print-paper-size">{t('settings.print.paperSize')}</Label>
                    <select
                      id="print-paper-size"
                      value={labForm.printPaperSize}
                      onChange={(e) => setLabForm({ ...labForm, printPaperSize: e.target.value })}
                      className="h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    >
                      <option value="A4">A4</option>
                      <option value="A5">A5</option>
                      <option value="Letter">Letter</option>
                    </select>
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="print-orientation">{t('settings.print.orientation')}</Label>
                    <select
                      id="print-orientation"
                      value={labForm.printOrientation}
                      onChange={(e) => setLabForm({ ...labForm, printOrientation: e.target.value })}
                      className="h-9 w-full rounded-md border border-input bg-transparent px-3 text-sm"
                    >
                      <option value="Portrait">{t('settings.print.portrait')}</option>
                      <option value="Landscape">{t('settings.print.landscape')}</option>
                    </select>
                  </div>
                </div>

                {labError && (
                  <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                    {labError}
                  </div>
                )}
                {labSuccess && (
                  <div className="rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700">
                    {t('settings.saved')}
                  </div>
                )}

                <div className="flex justify-end">
                  <Button onClick={handleLabSave} disabled={labSaving}>
                    {labSaving ? t('common.saving') : t('common.save')}
                  </Button>
                </div>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle className="text-base">{t('settings.print.preview')}</CardTitle></CardHeader>
              <CardContent>
                <iframe
                  title={t('settings.print.preview')}
                  srcDoc={previewHtml}
                  className="h-[420px] w-full rounded-md border bg-slate-100"
                />
              </CardContent>
            </Card>
          </div>
        </TabsContent>

        <TabsContent value="language">
          <Card>
            <CardHeader><CardTitle className="text-base">{t('common.language')}</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              <div className="flex items-center gap-4">
                <Button
                  variant={language === 'en' ? 'default' : 'outline'}
                  onClick={() => setLanguage('en')}
                  className="gap-2"
                >
                  <Globe className="w-4 h-4" />
                  {t('common.english')}
                </Button>
                <Button
                  variant={language === 'ar' ? 'default' : 'outline'}
                  onClick={() => setLanguage('ar')}
                  className="gap-2"
                >
                  <Globe className="w-4 h-4" />
                  {t('common.arabic')}
                </Button>
              </div>
              <p className="text-sm text-muted-foreground">
                {t('settings.currentDirection', { direction: isRTL ? t('settings.rtl') : t('settings.ltr') })}
              </p>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="notifications">
          <Card>
            <CardHeader><CardTitle className="text-base">{t('settings.notificationPrefs')}</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              {prefsLoading && <LoadingState />}
              {prefsError && (
                <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                  {prefsError}
                </div>
              )}
              {prefsSuccess && (
                <div className="rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700">
                  {t('settings.saved')}
                </div>
              )}
              {!prefsLoading && (
                <>
                  <div className="grid grid-cols-[1fr_auto_auto] gap-4 text-xs font-semibold uppercase text-muted-foreground">
                    <span>{t('settings.notificationType')}</span>
                    <span>{t('settings.inApp')}</span>
                    <span>{t('settings.emailChannel')}</span>
                  </div>
                  {preferences.map((item) => (
                    <div
                      key={item.type}
                      className="grid grid-cols-[1fr_auto_auto] items-center gap-4 border-b border-border/60 pb-3 last:border-0 last:pb-0"
                    >
                      <Label className="flex-1">
                        {t(`settings.notifTypes.${item.type}`, { defaultValue: item.type })}
                      </Label>
                      <Switch
                        checked={item.inAppEnabled}
                        onCheckedChange={(checked) => togglePreference(item.type, 'inAppEnabled', checked)}
                      />
                      <Switch
                        checked={item.emailEnabled}
                        onCheckedChange={(checked) => togglePreference(item.type, 'emailEnabled', checked)}
                      />
                    </div>
                  ))}
                  <div className="flex justify-end">
                    <Button onClick={savePreferences} disabled={prefsSaving || prefsLoading}>
                      {prefsSaving ? t('common.saving') : t('common.save')}
                    </Button>
                  </div>
                </>
              )}
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="security">
          <Card>
            <CardHeader><CardTitle className="text-base">{t('settings.changePassword')}</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              {pwError && (
                <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                  {pwError}
                </div>
              )}
              {pwSuccess && (
                <div className="rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700">
                  {t('settings.passwordChanged')}
                </div>
              )}
              <div className="space-y-2">
                <Label htmlFor="currentPassword">{t('settings.currentPassword')}</Label>
                <Input
                  id="currentPassword"
                  type="password"
                  value={currentPassword}
                  onChange={(e) => setCurrentPassword(e.target.value)}
                  aria-invalid={Boolean(pwFieldErrors.currentPassword)}
                  aria-describedby={pwFieldErrors.currentPassword ? 'currentPassword-error' : undefined}
                />
                {pwFieldErrors.currentPassword && (
                  <p id="currentPassword-error" className="text-xs text-destructive">{pwFieldErrors.currentPassword}</p>
                )}
              </div>
              <div className="space-y-2">
                <Label htmlFor="newPassword">{t('settings.newPassword')}</Label>
                <Input
                  id="newPassword"
                  type="password"
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  aria-invalid={Boolean(pwFieldErrors.newPassword)}
                  aria-describedby={pwFieldErrors.newPassword ? 'newPassword-error' : undefined}
                />
                {pwFieldErrors.newPassword && (
                  <p id="newPassword-error" className="text-xs text-destructive">{pwFieldErrors.newPassword}</p>
                )}
              </div>
              <div className="space-y-2">
                <Label htmlFor="confirmPassword">{t('settings.confirmPassword')}</Label>
                <Input
                  id="confirmPassword"
                  type="password"
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                  aria-invalid={Boolean(pwFieldErrors.confirmPassword)}
                  aria-describedby={pwFieldErrors.confirmPassword ? 'confirmPassword-error' : undefined}
                />
                {pwFieldErrors.confirmPassword && (
                  <p id="confirmPassword-error" className="text-xs text-destructive">{pwFieldErrors.confirmPassword}</p>
                )}
              </div>
              <div className="flex justify-end">
                <Button onClick={handlePasswordChange} disabled={pwSaving}>
                  {pwSaving ? t('common.saving') : t('common.save')}
                </Button>
              </div>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}


