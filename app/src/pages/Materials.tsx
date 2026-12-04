import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, TestTube } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { inventoryService, unitsService } from '@/api/services';
import { mapMaterial, MATERIAL_TYPE_NUM } from '@/api/mappers';
import type { Material } from '@/types';
import type { SupplierLookupDto, UnitDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

const MATERIAL_TYPES = ['Metal', 'Ceramic', 'Resin', 'Zirconia', 'Wax', 'Impression', 'Consumable', 'Other'];

export default function Materials() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Material[]>(
    async () => (await inventoryService.materials(labId)).map(mapMaterial),
    [labId],
  );
  const { data: suppliers } = useAsyncData<SupplierLookupDto[]>(
    async () => await inventoryService.suppliers(labId),
    [labId],
  );
  const { data: units } = useAsyncData<UnitDto[]>(
    async () => await unitsService.list(labId, true),
    [labId],
  );

  const materials = data ?? [];
  const supplierOptions = (suppliers ?? []).map((s) => ({ value: String(s.supplierID), label: s.supplierName }));
  const typeOptions = MATERIAL_TYPES.map((v) => ({ value: v, label: t(`materials.types.${v}`, v) }));
  const unitOptions = (units ?? []).map((u) => ({
    value: String(u.unitID),
    label: u.symbol ? `${u.name} (${u.symbol})` : u.name,
  }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Material | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Material | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = materials.filter(
    (m) =>
      search === '' ||
      m.name.toLowerCase().includes(search.toLowerCase()) ||
      m.type.toLowerCase().includes(search.toLowerCase()),
  );

  const statusColors = {
    in_stock: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
    low_stock: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
    out_of_stock: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  };

  const fields: FieldDef[] = [
    { name: 'materialName', label: t('materials.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'materialType', label: t('materials.type'), type: 'select', options: typeOptions, required: true },
    { name: 'supplierID', label: t('materials.supplier'), type: 'select', options: supplierOptions },
    { name: 'unitID', label: t('materials.unit'), type: 'select', options: unitOptions, required: true },
    { name: 'minStockLevel', label: t('materials.minStock'), type: 'number', min: 0 },
    { name: 'reorderQty', label: t('materials.reorderQty'), type: 'number', min: 0 },
    { name: 'unitCost', label: t('materials.unitPrice'), type: 'number', min: 0 },
    { name: 'isActive', label: t('materials.status'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (m: Material) => { setEditing(m); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        materialName: editing.name,
        materialType: editing.type,
        supplierID: editing.supplierId ? String(editing.supplierId) : '',
        unitID: editing.unitId ? String(editing.unitId) : '',
        minStockLevel: editing.minStock,
        reorderQty: editing.reorderQty,
        unitCost: editing.unitPrice,
        isActive: editing.isActive,
      }
    : {
        materialName: '',
        materialType: 'Other',
        supplierID: '',
        unitID: '',
        minStockLevel: 0,
        reorderQty: 0,
        unitCost: 0,
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const selectedUnit = (units ?? []).find((u) => String(u.unitID) === String(values.unitID));
      const payload = {
        supplierID: values.supplierID ? Number(values.supplierID) : null,
        unitID: values.unitID ? Number(values.unitID) : null,
        materialName: String(values.materialName ?? ''),
        materialType: MATERIAL_TYPE_NUM[String(values.materialType ?? 'Other')] ?? MATERIAL_TYPE_NUM.Other,
        unit: selectedUnit?.name ?? '',
        minStockLevel: Number(values.minStockLevel ?? 0),
        reorderQty: Number(values.reorderQty ?? 0),
        unitCost: Number(values.unitCost ?? 0),
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await inventoryService.updateMaterial(editing.id, payload);
      } else {
        await inventoryService.createMaterial(payload);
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
      await inventoryService.deleteMaterial(deleteTarget.id);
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
        <h1 className="text-2xl font-bold">{t('materials.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('materials.newMaterial')}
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
                  <TableHead className={isRTL ? 'text-right' : ''}>{t('common.actions')}</TableHead>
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
                    <TableCell>{t(`materials.types.${m.type}`, m.type)}</TableCell>
                    <TableCell>{m.supplier}</TableCell>
                    <TableCell>${m.unitPrice}</TableCell>
                    <TableCell>{m.stockQuantity} <span className="text-muted-foreground text-xs">/ {m.minStock} {t('materials.minShort')}</span></TableCell>
                    <TableCell>
                      <Badge variant="outline" className={statusColors[m.status]}>{t(`materials.statuses.${m.status}`, m.status.replace('_', ' '))}</Badge>
                    </TableCell>
                    <TableCell>
                      <div className={cn('flex items-center gap-1', isRTL && 'flex-row-reverse')}>
                        <Button variant="ghost" size="sm" onClick={() => openEdit(m)}>{t('common.edit')}</Button>
                        <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setDeleteTarget(m)}>{t('common.delete')}</Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('materials.editMaterial') : t('materials.newMaterial')}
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
