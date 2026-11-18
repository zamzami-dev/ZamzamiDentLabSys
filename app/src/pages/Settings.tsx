import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Globe, Building2, Bell, Shield } from 'lucide-react';

export default function Settings() {
  const { t } = useTranslation();
  const { language, isRTL, setLanguage } = useLanguage();

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">{t('nav.settings')}</h1>

      <Tabs defaultValue="general">
        <TabsList className="mb-4">
          <TabsTrigger value="general" className="gap-2"><Building2 className="w-4 h-4" /> General</TabsTrigger>
          <TabsTrigger value="language" className="gap-2"><Globe className="w-4 h-4" /> Language</TabsTrigger>
          <TabsTrigger value="notifications" className="gap-2"><Bell className="w-4 h-4" /> Notifications</TabsTrigger>
          <TabsTrigger value="security" className="gap-2"><Shield className="w-4 h-4" /> Security</TabsTrigger>
        </TabsList>

        <TabsContent value="general">
          <Card>
            <CardHeader><CardTitle className="text-base">Laboratory Information</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="space-y-2"><Label>Lab Name</Label><Input defaultValue="DentalLab Pro" /></div>
                <div className="space-y-2"><Label>Contact Email</Label><Input defaultValue="contact@dentallab.com" /></div>
                <div className="space-y-2"><Label>Phone</Label><Input defaultValue="+20 123 456 7890" /></div>
                <div className="space-y-2"><Label>Address</Label><Input defaultValue="123 Dental Street, Cairo" /></div>
              </div>
              <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
                <Button>{t('common.save')}</Button>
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
                Current direction: {isRTL ? 'RTL (Right to Left)' : 'LTR (Left to Right)'}
              </p>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="notifications">
          <Card>
            <CardHeader><CardTitle className="text-base">Notification Preferences</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              {['New case received', 'Case status changed', 'Payment received', 'Low stock alert', 'Overdue case', 'Invoice due'].map((item) => (
                <div key={item} className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
                  <Label className="flex-1">{item}</Label>
                  <Switch defaultChecked />
                </div>
              ))}
              <div className={cn('flex justify-end pt-4', isRTL && 'flex-row-reverse')}>
                <Button>{t('common.save')}</Button>
              </div>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="security">
          <Card>
            <CardHeader><CardTitle className="text-base">Change Password</CardTitle></CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-2"><Label>Current Password</Label><Input type="password" /></div>
              <div className="space-y-2"><Label>New Password</Label><Input type="password" /></div>
              <div className="space-y-2"><Label>Confirm Password</Label><Input type="password" /></div>
              <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
                <Button>{t('common.save')}</Button>
              </div>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}
