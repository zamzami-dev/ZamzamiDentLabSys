import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { dentists } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Stethoscope, Phone, Mail, Building2 } from 'lucide-react';

export default function Dentists() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filtered = dentists.filter((d) =>
    search === '' || d.name.toLowerCase().includes(search.toLowerCase()) || d.specialty.toLowerCase().includes(search.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('dentists.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('dentists.newDentist')}</Button>
      </div>
      <Card><CardContent className="p-4">
        <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
          <div className="relative flex-1 max-w-sm">
            <Search className={cn('absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground', isRTL ? 'right-3' : 'left-3')} />
            <Input placeholder={t('common.search')} value={search} onChange={(e) => setSearch(e.target.value)} className={isRTL ? 'pr-10' : 'pl-10'} />
          </div>
        </div>
      </CardContent></Card>
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {filtered.map((d) => (
          <Card key={d.id} className="hover:shadow-md transition-shadow">
            <CardContent className="p-5">
              <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
                  <Stethoscope className="w-6 h-6 text-primary" />
                </div>
                <div className={isRTL ? 'text-right' : ''}>
                  <h3 className="font-semibold">{d.name}</h3>
                  <Badge variant="outline" className="text-xs">{d.specialty}</Badge>
                </div>
              </div>
              <div className="mt-4 space-y-2">
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                  <Building2 className="w-4 h-4" /><span>{d.clinicName}</span>
                </div>
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                  <Phone className="w-4 h-4" /><span>{d.phone}</span>
                </div>
                <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                  <Mail className="w-4 h-4" /><span>{d.email}</span>
                </div>
              </div>
              <div className="mt-4 pt-3 border-t border-border">
                <div className={cn('flex items-center justify-between text-sm', isRTL && 'flex-row-reverse')}>
                  <span className="text-muted-foreground">{t('cases.title')}</span><span className="font-semibold">{d.casesCount}</span>
                </div>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>
    </div>
  );
}
