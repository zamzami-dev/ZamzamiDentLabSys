import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Progress } from '@/components/ui/progress';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { AlertTriangle, ArrowDown, ArrowUp, Package, TrendingUp } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { inventoryService } from '@/api/services';
import { mapMaterial, MOVEMENT_TYPE_NUM } from '@/api/mappers';
import type { Material } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

const MOVEMENT_TYPES = ['IN', 'OUT', 'RETURN', 'SCRAP', 'ADJUST'];

export default function Inventory() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Material[]>(
    async () => (await inventoryService.materials(labId)).map(mapMaterial),
    [labId],
  );

  const materials = data ?? [];
  const lowStock = materials.filter((m) => m.status === 'low_stock' || m.status === 'out_of_stock');
  const inStock = materials.filter((m) => m.status === 'in_stock');

  const [movementOpen, setMovementOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const materialOptions = materials.map((m) => ({ value: String(m.id), label: m.name }));

  const fields: FieldDef[] = [
    { name: 'materialID', label: t('common.material'), type: 'select', options: materialOptions, required: true },
    { name: 'movementType', label: t('common.movementType'), type: 'select', options: MOVEMENT_TYPES.map((v) => ({ value: v, label: t(`inventory.movements.${v}`, v) })), required: true },
    { name: 'qty', label: t('common.quantity'), type: 'number', required: true, min: 0.01 },
    { name: 'unitCost', label: t('common.unitCost'), type: 'number', min: 0 },
    { name: 'reference', label: t('common.reference'), type: 'text', maxLength: 100 },
    { name: 'notes', label: t('common.notes'), type: 'textarea', maxLength: 500 },
  ];

  const initialValues = {
    materialID: '',
    movementType: 'IN',
    qty: 0,
    unitCost: 0,
    reference: '',
    notes: '',
  };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      await inventoryService.recordMovement({
        materialID: Number(values.materialID),
        movementType: MOVEMENT_TYPE_NUM[String(values.movementType ?? 'IN')] ?? MOVEMENT_TYPE_NUM.IN,
        qty: Number(values.qty ?? 0),
        unitCost: Number(values.unitCost ?? 0),
        reference: values.reference ? String(values.reference) : null,
        notes: values.notes ? String(values.notes) : null,
      });
      setMovementOpen(false);
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <h1 className="text-2xl font-bold">{t('inventory.title')}</h1>
        <Button variant="outline" onClick={() => { setFormError(null); setMovementOpen(true); }}>
          <TrendingUp className="w-4 h-4 mr-2" />
          {t('inventory.adjustStock')}
        </Button>
      </div>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}

      {!loading && !error && (
        <>
          {/* Summary Cards */}
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            <Card>
              <CardContent className="p-4">
                <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                  <div className="w-10 h-10 rounded-lg bg-green-500/10 flex items-center justify-center">
                    <Package className="w-5 h-5 text-green-500" />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <p className="text-2xl font-bold">{inStock.length}</p>
                    <p className="text-xs text-muted-foreground">{t('inventory.currentStock')}</p>
                  </div>
                </div>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                  <div className="w-10 h-10 rounded-lg bg-amber-500/10 flex items-center justify-center">
                    <ArrowDown className="w-5 h-5 text-amber-500" />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <p className="text-2xl font-bold">{lowStock.length}</p>
                    <p className="text-xs text-muted-foreground">{t('inventory.lowStock')}</p>
                  </div>
                </div>
              </CardContent>
            </Card>
            <Card>
              <CardContent className="p-4">
                <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                  <div className="w-10 h-10 rounded-lg bg-blue-500/10 flex items-center justify-center">
                    <ArrowUp className="w-5 h-5 text-blue-500" />
                  </div>
                  <div className={isRTL ? 'text-right' : ''}>
                    <p className="text-2xl font-bold">{materials.length}</p>
                    <p className="text-xs text-muted-foreground">{t('materials.title')}</p>
                  </div>
                </div>
              </CardContent>
            </Card>
          </div>

          {/* Low Stock Alert */}
          <Card className="border-amber-200 dark:border-amber-800">
            <CardHeader>
              <CardTitle className="text-base flex items-center gap-2 text-amber-700 dark:text-amber-400">
                <AlertTriangle className="w-5 h-5" />
                {t('inventory.lowStock')}
              </CardTitle>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                {lowStock.length === 0 && <EmptyState message={t('common.noData')} />}
                {lowStock.map((m) => {
                  const percent = Math.min(100, m.minStock > 0 ? (m.stockQuantity / m.minStock) * 100 : 100);
                  return (
                    <div key={m.id}>
                      <div className={cn('flex items-center justify-between mb-1', isRTL && 'flex-row-reverse')}>
                        <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                          <span className="font-medium text-sm">{m.name}</span>
                          <Badge variant="outline" className={m.status === 'out_of_stock' ? 'bg-red-100 text-red-700' : 'bg-amber-100 text-amber-700'}>
                            {m.stockQuantity} / {m.minStock}
                          </Badge>
                        </div>
                        <span className="text-xs text-muted-foreground">{percent.toFixed(0)}%</span>
                      </div>
                      <Progress value={percent} className="h-2" />
                    </div>
                  );
                })}
              </div>
            </CardContent>
          </Card>

          {/* All Materials Stock */}
          <Card>
            <CardHeader>
              <CardTitle className="text-base">{t('inventory.currentStock')}</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                {materials.map((m) => {
                  const percent = Math.min(100, (m.stockQuantity / (m.minStock * 5 || 1)) * 100);
                  return (
                    <div key={m.id}>
                      <div className={cn('flex items-center justify-between mb-1', isRTL && 'flex-row-reverse')}>
                        <span className="font-medium text-sm">{m.name}</span>
                        <span className="text-xs text-muted-foreground">{m.stockQuantity} units</span>
                      </div>
                      <Progress value={percent} className="h-2" />
                    </div>
                  );
                })}
              </div>
            </CardContent>
          </Card>
        </>
      )}

      <EntityFormDialog
        open={movementOpen}
        onOpenChange={setMovementOpen}
        title={t('inventory.adjustStock')}
        fields={fields}
        initialValues={initialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />
    </div>
  );
}
