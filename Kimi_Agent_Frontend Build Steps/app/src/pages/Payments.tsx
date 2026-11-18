import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { payments } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search } from 'lucide-react';

const methodColors: Record<string, string> = {
  cash: 'bg-green-100 text-green-700',
  check: 'bg-blue-100 text-blue-700',
  bank: 'bg-purple-100 text-purple-700',
  card: 'bg-cyan-100 text-cyan-700',
  other: 'bg-gray-100 text-gray-700',
};

export default function Payments() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filtered = payments.filter((p) =>
    search === '' || p.invoiceNumber.toLowerCase().includes(search.toLowerCase()) || p.clinicName.toLowerCase().includes(search.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('payments.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('payments.newPayment')}</Button>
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
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.invoiceNumber')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.clinic')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.amount')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.paymentMethod')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.date')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('payments.reference')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {filtered.map((p) => (
                <TableRow key={p.id}>
                  <TableCell className="font-medium">{p.invoiceNumber}</TableCell>
                  <TableCell>{p.clinicName}</TableCell>
                  <TableCell className="text-green-600 font-semibold">${p.amount.toLocaleString()}</TableCell>
                  <TableCell><Badge variant="outline" className={methodColors[p.method]}>{t(`payments.methods.${p.method}`)}</Badge></TableCell>
                  <TableCell>{p.date}</TableCell>
                  <TableCell>{p.reference}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </div>
  );
}
