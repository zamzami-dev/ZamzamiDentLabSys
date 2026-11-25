import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { labsService, authService } from '@/api/services';
import { LoadingState, ErrorState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';
import { Globe, Building2, Bell, Shield } from 'lucide-react';

export default function Settings() {
  const { t } = useTranslation();
  const { language, isRTL, setLanguage } = useLanguage();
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
  });
  const [labSaving, setLabSaving] = useState(false);
  const [labError, setLabError] = useState<string | null>(null);
  const [labSuccess, setLabSuccess] = useState(false);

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

  const handleLabSave = async () => {
    setLabSaving(true);
    setLabError(null);
    setLabSuccess(false);
    try {
      await labsService.updateCurrent(labForm);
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
    if (!currentPassword || !newPassword) {
      setPwError(t('settings.fillAllFields'));
      return;
    }
    if (newPassword !== confirmPassword) {
      setPwError(t('settings.passwordsMismatch'));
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
                  <Label>{t('settings.labName')}</Label>
                  <Input value={labForm.labName} onChange={(e) => setLabForm({ ...labForm, labName: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.ownerName')}</Label>
                  <Input value={labForm.ownerName} onChange={(e) => setLabForm({ ...labForm, ownerName: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.phone')}</Label>
                  <Input value={labForm.phone} onChange={(e) => setLabForm({ ...labForm, phone: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.email')}</Label>
                  <Input value={labForm.email} onChange={(e) => setLabForm({ ...labForm, email: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.address')}</Label>
                  <Input value={labForm.address} onChange={(e) => setLabForm({ ...labForm, address: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.city')}</Label>
                  <Input value={labForm.city} onChange={(e) => setLabForm({ ...labForm, city: e.target.value })} />
                </div>
                <div className="space-y-2">
                  <Label>{t('settings.country')}</Label>
                  <Input value={labForm.country} onChange={(e) => setLabForm({ ...labForm, country: e.target.value })} />
                </div>
              </div>
              <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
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
              <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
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
              {[
                { key: 'notifNewCase', label: t('settings.notifNewCase') },
                { key: 'notifStatusChanged', label: t('settings.notifStatusChanged') },
                { key: 'notifPayment', label: t('settings.notifPayment') },
                { key: 'notifLowStock', label: t('settings.notifLowStock') },
                { key: 'notifOverdue', label: t('settings.notifOverdue') },
                { key: 'notifInvoiceDue', label: t('settings.notifInvoiceDue') },
              ].map((item) => (
                <div key={item.key} className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
                  <Label className="flex-1">{item.label}</Label>
                  <Switch defaultChecked />
                </div>
              ))}
              <p className="text-xs text-muted-foreground">
                {t('settings.notifNotPersisted')}
              </p>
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
                <Label>{t('settings.currentPassword')}</Label>
                <Input type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} />
              </div>
              <div className="space-y-2">
                <Label>{t('settings.newPassword')}</Label>
                <Input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
              </div>
              <div className="space-y-2">
                <Label>{t('settings.confirmPassword')}</Label>
                <Input type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} />
              </div>
              <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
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


