import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { products } from '@/data/mock';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Package } from 'lucide-react';

export default function Products() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const [search, setSearch] = useState('');

  const filtered = products.filter((p) =>
    search === '' || p.name.toLowerCase().includes(search.toLowerCase()) || p.category.toLowerCase().includes(search.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('products.title')}</h1>
        <Button><Plus className="w-4 h-4 mr-2" />{t('products.newProduct')}</Button>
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
        {filtered.map((p) => (
          <Card key={p.id} className="hover:shadow-md transition-shadow">
            <CardContent className="p-5">
              <div className={cn('flex items-start justify-between', isRTL && 'flex-row-reverse')}>
                <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                  <div className="w-10 h-10 rounded-lg bg-primary/10 flex items-center justify-center">
                    <Package className="w-5 h-5 text-primary" />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <h3 className="font-semibold">{p.name}</h3>
                    <Badge variant="outline" className="text-xs">{t(`products.categories.${p.category}`)}</Badge>
                  </div>
                </div>
                <Badge variant={p.status === 'active' ? 'default' : 'secondary'}>{p.status}</Badge>
              </div>
              <p className="mt-3 text-sm text-muted-foreground">{p.description}</p>
              <div className="mt-4 pt-3 border-t border-border">
                <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
                  <span className="text-sm text-muted-foreground">{t('products.basePrice')}</span>
                  <span className="font-semibold text-lg">${p.basePrice.toLocaleString()}</span>
                </div>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>
    </div>
  );
}
