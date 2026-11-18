import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { patients } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, User } from 'lucide-react';

export default function Patients() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filtered = patients.filter((p) =>
    search === '' || p.name.toLowerCase().includes(search.toLowerCase()) || p.phone.includes(search)
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('patients.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('patients.newPatient')}</Button>
      </div>
      <Card><CardContent className="p-4">
        <div className={cn('flex items-center gap-4', isRTL && 'flex-row-reverse')}>
          <div className="relative flex-1 max-w-sm">
            <Search className={cn('absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground', isRTL ? 'right-3' : 'left-3')} />
            <Input placeholder={t('common.search')} value={search} onChange={(e) => setSearch(e.target.value)} className={isRTL ? 'pr-10' : 'pl-10'} />
          </div>
        </div>
      </CardContent></Card>
      <Card>
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('patients.name')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('patients.gender')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('patients.age')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('patients.phone')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('patients.dentist')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.title')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {filtered.map((p) => (
                <TableRow key={p.id}>
                  <TableCell>
                    <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                      <div className="w-8 h-8 rounded-full bg-primary/10 flex items-center justify-center">
                        <User className="w-4 h-4 text-primary" />
                      </div>
                      <span className="font-medium">{p.name}</span>
                    </div>
                  </TableCell>
                  <TableCell><Badge variant="outline">{t(`patients.${p.gender}`)}</Badge></TableCell>
                  <TableCell>{p.age}</TableCell>
                  <TableCell>{p.phone}</TableCell>
                  <TableCell>{p.dentistName}</TableCell>
                  <TableCell>{p.casesCount}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </div>
  );
}
