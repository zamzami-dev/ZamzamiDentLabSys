import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Package } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { productsService } from '@/api/services';
import { mapProduct } from '@/api/mappers';
import type { Product } from '@/types';
import type { ProductCategoryDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Products() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Product[]>(
    async () => (await productsService.list(labId)).map(mapProduct),
    [labId],
  );
  const { data: categories } = useAsyncData<ProductCategoryDto[]>(
    async () => await productsService.categories(labId),
    [labId],
  );

  const products = data ?? [];
  const categoryOptions = (categories ?? []).map((c) => ({
    value: String(c.categoryID),
    label: c.categoryName,
  }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Product | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Product | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = products.filter(
    (p) =>
      search === '' ||
      p.name.toLowerCase().includes(search.toLowerCase()) ||
      (p.categoryName ?? '').toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'productCode', label: t('common.productCode'), type: 'text', required: true, minLength: 1, maxLength: 50 },
    { name: 'productName', label: t('products.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'categoryID', label: t('products.category'), type: 'select', options: categoryOptions },
    { name: 'material', label: t('common.material'), type: 'text', maxLength: 100 },
    { name: 'basePrice', label: t('products.basePrice'), type: 'number', required: true, min: 0 },
    { name: 'turnaroundDays', label: t('common.turnaroundDays'), type: 'number', min: 0, max: 255 },
    { name: 'requiresShade', label: t('common.requiresShade'), type: 'checkbox' },
    { name: 'isActive', label: t('products.status'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (p: Product) => { setEditing(p); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        productCode: editing.productCode,
        productName: editing.name,
        categoryID: editing.categoryId ? String(editing.categoryId) : '',
        material: editing.description,
        basePrice: editing.basePrice,
        turnaroundDays: editing.turnaroundDays,
        requiresShade: editing.requiresShade,
        isActive: editing.status === 'active',
      }
    : {
        productCode: '',
        productName: '',
        categoryID: '',
        material: '',
        basePrice: 0,
        turnaroundDays: 3,
        requiresShade: true,
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        categoryID: values.categoryID ? Number(values.categoryID) : null,
        productCode: String(values.productCode ?? ''),
        productName: String(values.productName ?? ''),
        material: values.material ? String(values.material) : null,
        basePrice: Number(values.basePrice ?? 0),
        turnaroundDays: Number(values.turnaroundDays ?? 3),
        requiresShade: Boolean(values.requiresShade),
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await productsService.update(editing.id, payload);
      } else {
        await productsService.create(payload);
      }
      setDialogOpen(false);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await productsService.delete(deleteTarget.id);
      setDeleteTarget(null);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('products.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('products.newProduct')}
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

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && filtered.length === 0 && <EmptyState />}

      {!loading && !error && filtered.length > 0 && (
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
                      <Badge variant="outline" className="text-xs">{p.categoryName || p.category}</Badge>
                    </div>
                  </div>
                  <Badge variant={p.status === 'active' ? 'default' : 'secondary'}>{t(`products.${p.status}`)}</Badge>
                </div>
                <p className="mt-3 text-sm text-muted-foreground">{p.description}</p>
                <div className="mt-4 pt-3 border-t border-border">
                  <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
                    <span className="text-sm text-muted-foreground">{t('products.basePrice')}</span>
                    <span className="font-semibold text-lg">${p.basePrice.toLocaleString()}</span>
                  </div>
                </div>
                <div className={cn('flex items-center gap-2 mt-3', isRTL && 'flex-row-reverse')}>
                  <Button variant="outline" size="sm" onClick={() => openEdit(p)}>
                    {t('common.edit')}
                  </Button>
                  <Button variant="destructive" size="sm" onClick={() => setDeleteTarget(p)}>
                    {t('common.delete')}
                  </Button>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('products.editProduct') : t('products.newProduct')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: deleteTarget?.name ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}
