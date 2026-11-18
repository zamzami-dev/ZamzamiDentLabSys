import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { clinics } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Building2, Phone, Mail, MapPin } from 'lucide-react';

export default function Clinics() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filteredClinics = clinics.filter((c) =>
    search === '' ||
    c.name.toLowerCase().includes(search.toLowerCase()) ||
    c.contactPerson.toLowerCase().includes(search.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('clinics.title')}</h1>
        <Button>
          <Plus className="w-4 h-4 mr-2" />
          {t('clinics.newClinic')}
        </Button>
      </div>

      <Card>
        <CardContent className="p-4">
          <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
            <div className="relative flex-1 max-w-sm">
              <Search className={cn('absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground', isRTL ? 'right-3' : 'left-3')} />
              <Input
                placeholder={t('common.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className={isRTL ? 'pr-10' : 'pl-10'}
              />
            </div>
          </div>
        </CardContent>
      </Card>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {filteredClinics.map((clinic) => (
          <Card key={clinic.id} className="hover:shadow-md transition-shadow">
            <CardContent className="p-5">
              <div className={cn('flex items-start justify-between', isRTL && 'flex-row-reverse')}>
                <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                  <div className="w-10 h-10 rounded-lg bg-primary/10 flex items-center justify-center">
                    <Building2 className="w-5 h-5 text-primary" />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <h3 className="font-semibold">{clinic.name}</h3>
                    <p className="text-sm text-muted-foreground">{clinic.contactPerson}</p>
                  </div>
                </div>
                <Badge variant={clinic.status === 'active' ? 'default' : 'secondary'}>
                  {t(`clinics.${clinic.status}`)}
                </Badge>
              </div>

              <div className="mt-4 space-y-2">
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}
                >
                  <Phone className="w-4 h-4" />
                  <span>{clinic.phone}</span>
                </div>
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                  <Mail className="w-4 h-4" />
                  <span>{clinic.email}</span>
                </div>
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                  <MapPin className="w-4 h-4" />
                  <span>{clinic.address}, {clinic.city}</span>
                </div>
              </div>

              <div className="mt-4 pt-3 border-t border-border">
                <div className={cn('flex items-center justify-between text-sm', isRTL && 'flex-row-reverse')}>
                  <span className="text-muted-foreground">{t('cases.title')}</span>
                  <span className="font-semibold">{clinic.casesCount}</span>
                </div>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>
    </div>
  );
}
