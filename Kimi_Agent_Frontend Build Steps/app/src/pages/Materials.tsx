import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { materials } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, TestTube } from 'lucide-react';

export default function Materials() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filtered = materials.filter((m) =>
    search === '' || m.name.toLowerCase().includes(search.toLowerCase()) || m.type.toLowerCase().includes(search.toLowerCase())
  );

  const statusColors = {
    in_stock: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
    low_stock: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
    out_of_stock: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('materials.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('materials.newMaterial')}</Button>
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
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.name')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.type')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.supplier')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.unitPrice')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.stockQuantity')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('materials.status')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {filtered.map((m) => (
                <TableRow key={m.id}>
                  <TableCell>
                    <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                      <div className="w-8 h-8 rounded-lg bg-primary/10 flex items-center justify-center">
                        <TestTube className="w-4 h-4 text-primary" />
                      </div>
                      <span className="font-medium">{m.name}</span>
                    </div>
                  </TableCell>
                  <TableCell>{m.type}</TableCell>
                  <TableCell>{m.supplier}</TableCell>
                  <TableCell>${m.unitPrice}</TableCell>
                  <TableCell>{m.stockQuantity} <span className="text-muted-foreground text-xs">/ {m.minStock} min</span></TableCell>
                  <TableCell><Badge variant="outline" className={statusColors[m.status]}>{m.status.replace('_', ' ')}</Badge></TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </div>
  );
}
