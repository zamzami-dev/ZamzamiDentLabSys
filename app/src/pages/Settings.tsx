import { useState, useEffect } from 'react';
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
import { useAsyncData } from '@/hooks/useAsyncData';
import { labsService, authService, notificationsService } from '@/api/services';
import type { NotificationPreferenceDto } from '@/api/types';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { validateField, type FieldDef } from '@/components/common/EntityFormDialog';
import { getErrorMessage } from '@/api/client';
import { Globe, Building2, Bell, Shield } from 'lucide-react';

const NOTIFICATION_TYPE_VALUES: Record<string, number> = {
  CaseReady: 1,
  CaseDue: 2,
  StockLow: 3,
  ReworkRequest: 4,
  PaymentReceived: 5,
  InvoiceOverdue: 6,
  SystemAlert: 7,
};

export default function Settings() {
  const { t } = useTranslation();
  const { language, isRTL, setLanguage } = useLanguage();
  const { setCurrency } = useCurrency();
  const { user } = useAuth();

  const { data: lab, loading, error, reload } = useAsyncData(
    async () => await labsService.current(),
    [],
  );

  const [labForm, setLabForm] = useState({
    labName: '',
    ownerName: '',
    phone: '',
    email: '',
    address: '',
    country: '',
    city: '',
    currency: DEFAULT_CURRENCY,
  });
  const [labSaving, setLabSaving] = useState(false);
  const [labError, setLabError] = useState<string | null>(null);
  const [labSuccess, setLabSuccess] = useState(false);
  const [labFieldErrors, setLabFieldErrors] = useState<Record<string, string>>({});

  const labFields: FieldDef[] = [
    { name: 'labName', label: t('settings.labName'), required: true, minLength: 2, maxLength: 150 },
    { name: 'ownerName', label: t('settings.ownerName'), required: true, minLength: 2, maxLength: 150 },
    { name: 'phone', label: t('settings.phone'), phone: true },
    { name: 'email', label: t('settings.email'), email: true },
    { name: 'address', label: t('settings.address'), maxLength: 250 },
    { name: 'city', label: t('settings.city'), maxLength: 100 },
    { name: 'country', label: t('settings.country'), maxLength: 100 },
  ];

  const labValue = (name: string) => labForm[name as keyof typeof labForm];

  useEffect(() => {
    if (lab) {
      setLabForm({
        labName: lab.labName ?? '',
        ownerName: lab.ownerName ?? '',
        phone: lab.phone ?? '',
        email: lab.email ?? '',
        address: lab.address ?? '',
        country: lab.country ?? '',
        city: lab.city ?? '',
        currency: lab.currency || DEFAULT_CURRENCY,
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
    let cancelled = false;
    setPrefsLoading(true);
    notificationsService.preferences()
      .then((items) => { if (!cancelled) setPreferences(items); })
      .catch((err) => { if (!cancelled) setPrefsError(getErrorMessage(err)); })
      .finally(() => { if (!cancelled) setPrefsLoading(false); });
    return () => { cancelled = true; };
  }, []);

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
    } catch (err) {
      setLabError(getErrorMessage(err));
    } finally {
      setLabSaving(false);
    }
  };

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
      <h1 className="text-2xl font-bold">{t('nav.settings')}</h1>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}

      <Tabs defaultValue="general">
        <TabsList className="mb-4">
          <TabsTrigger value="general" className="gap-2"><Building2 className="w-4 h-4" /> {t('settings.tabs.general')}</TabsTrigger>
          <TabsTrigger value="language" className="gap-2"><Globe className="w-4 h-4" /> {t('settings.tabs.language')}</TabsTrigger>
          <TabsTrigger value="notifications" className="gap-2"><Bell className="w-4 h-4" /> {t('settings.tabs.notifications')}</TabsTrigger>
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
              </div>
              <div className="flex justify-end">
                <Button onClick={handleLabSave} disabled={labSaving}>
                  {labSaving ? t('common.saving') : t('common.save')}
                </Button>
              </div>
            </CardContent>
          </Card>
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


