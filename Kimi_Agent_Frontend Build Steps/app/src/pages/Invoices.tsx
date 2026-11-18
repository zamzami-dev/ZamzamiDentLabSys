import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger,
} from '@/components/ui/dialog';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { invoices } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import type { Invoice } from '@/types';
import { Plus, Search, Eye } from 'lucide-react';

const statusColors: Record<string, string> = {
  draft: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-400',
  sent: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  paid: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
  partial: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
  overdue: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  cancelled: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-400',
};

export default function Invoices() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');
  const [selected, setSelected] = useState<Invoice | null>(null);

  const filtered = invoices.filter((i) =>
    search === '' || i.invoiceNumber.toLowerCase().includes(search.toLowerCase()) || i.clinicName.toLowerCase().includes(search.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('invoices.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('invoices.newInvoice')}</Button>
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
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.date')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.total')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.paid')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.balance')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.status')}</TableHead>
                <TableHead className={isRTL ? 'text-right' : ''}>{t('common.actions')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {filtered.map((inv) => (
                <TableRow key={inv.id}>
                  <TableCell className="font-medium">{inv.invoiceNumber}</TableCell>
                  <TableCell>{inv.clinicName}</TableCell>
                  <TableCell>{inv.date}</TableCell>
                  <TableCell>${inv.total.toLocaleString()}</TableCell>
                  <TableCell className="text-green-600">${inv.paid.toLocaleString()}</TableCell>
                  <TableCell className={inv.balance > 0 ? 'text-red-600' : ''}>${inv.balance.toLocaleString()}</TableCell>
                  <TableCell><Badge variant="outline" className={statusColors[inv.status]}>{t(`invoices.statuses.${inv.status}`)}</Badge></TableCell>
                  <TableCell>
                    <Dialog>
                      <DialogTrigger asChild>
                        <Button variant="ghost" size="icon" onClick={() => setSelected(inv)}><Eye className="w-4 h-4" /></Button>
                      </DialogTrigger>
                      <DialogContent className="max-w-2xl">
                        <DialogHeader><DialogTitle>{t('invoices.title')} - {inv.invoiceNumber}</DialogTitle></DialogHeader>
                        {selected && <InvoiceDetails invoice={selected} />}
                      </DialogContent>
                    </Dialog>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </div>
  );
}

function InvoiceDetails({ invoice }: { invoice: Invoice }) {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-4">
        <div><label className="text-sm text-muted-foreground">{t('invoices.clinic')}</label><p className="font-medium">{invoice.clinicName}</p></div>
        <div><label className="text-sm text-muted-foreground">{t('invoices.date')}</label><p className="font-medium">{invoice.date}</p></div>
        <div><label className="text-sm text-muted-foreground">{t('invoices.dueDate')}</label><p className="font-medium">{invoice.dueDate}</p></div>
        <div><label className="text-sm text-muted-foreground">{t('invoices.status')}</label><Badge variant="outline" className={statusColors[invoice.status]}>{t(`invoices.statuses.${invoice.status}`)}</Badge></div>
      </div>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className={isRTL ? 'text-right' : ''}>{t('cases.caseNumber')}</TableHead>
            <TableHead className={isRTL ? 'text-right' : ''}>{t('common.description')}</TableHead>
            <TableHead className={isRTL ? 'text-right' : ''}>{t('invoices.total')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {invoice.items.map((item) => (
            <TableRow key={item.id}>
              <TableCell>{item.caseNumber}</TableCell>
              <TableCell>{item.description}</TableCell>
              <TableCell>${item.total.toLocaleString()}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <div className={cn('flex justify-end', isRTL && 'flex-row-reverse')}>
        <div className="space-y-1 text-right">
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.subtotal')}</span><span>${invoice.subtotal.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.tax')}</span><span>${invoice.tax.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8', isRTL && 'flex-row-reverse')}>
            <span className="text-muted-foreground">{t('invoices.discount')}</span><span className="text-red-500">-${invoice.discount.toLocaleString()}</span>
          </div>
          <div className={cn('flex justify-between gap-8 font-bold text-lg', isRTL && 'flex-row-reverse')}>
            <span>{t('invoices.total')}</span><span>${invoice.total.toLocaleString()}</span>
          </div>
        </div>
      </div>
    </div>
  );
}
