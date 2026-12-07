import { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useFormat } from '@/hooks/useFormat';
import { AlertTriangle, ArrowLeftRight, Package, TrendingUp } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { inventoryService } from '@/api/services';
import { mapMaterial, MOVEMENT_TYPE_NUM } from '@/api/mappers';
import type { Material } from '@/types';
import type { InventoryMovementDto, PaginatedList } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

const MOVEMENT_TYPES = ['IN', 'OUT', 'RETURN', 'SCRAP', 'ADJUST'];

interface MovementFilters {
  materialId: string;
  movementType: string;
  from: string;
  to: string;
  search: string;
}

const EMPTY_FILTERS: MovementFilters = {
  materialId: '',
  movementType: '',
  from: '',
  to: '',
  search: '',
};

const MOVEMENT_BADGE: Record<string, string> = {
  IN: 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400',
  OUT: 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400',
  RETURN: 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-400',
  SCRAP: 'bg-slate-100 text-slate-700 dark:bg-slate-900/30 dark:text-slate-300',
  ADJUST: 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400',
};

export default function Inventory() {
  const { t } = useTranslation();
  const { money, number, date } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Material[]>(
    async () => (await inventoryService.materials(labId)).map(mapMaterial),
    [labId],
  );

  const materials = data ?? [];
  const lowStock = materials.filter((m) => m.status === 'low_stock' || m.status === 'out_of_stock');
  const inStock = materials.filter((m) => m.status === 'in_stock');
  const totalStockValue = materials.reduce((sum, m) => sum + m.stockQuantity * m.unitPrice, 0);

  const materialOptions = materials.map((m) => ({ value: String(m.id), label: m.name }));

  // ---- Stock adjustment form ----
  const [movementOpen, setMovementOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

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

  // ---- Movement history ----
  const [draftFilters, setDraftFilters] = useState<MovementFilters>(EMPTY_FILTERS);
  const [appliedFilters, setAppliedFilters] = useState<MovementFilters>(EMPTY_FILTERS);
  const [movementPage, setMovementPage] = useState(1);
  const [movementData, setMovementData] = useState<PaginatedList<InventoryMovementDto> | null>(null);
  const [movementLoading, setMovementLoading] = useState(false);
  const [movementError, setMovementError] = useState<string | null>(null);

  const loadMovements = useCallback(
    async (page: number) => {
      setMovementLoading(true);
      setMovementError(null);
      try {
        const result = await inventoryService.movements(labId, {
          materialId: appliedFilters.materialId ? Number(appliedFilters.materialId) : undefined,
          movementType: appliedFilters.movementType ? Number(appliedFilters.movementType) : undefined,
          from: appliedFilters.from || undefined,
          to: appliedFilters.to || undefined,
          search: appliedFilters.search.trim() || undefined,
          page,
          pageSize: 25,
        });
        setMovementData(result);
      } catch (err) {
        setMovementError(getErrorMessage(err));
      } finally {
        setMovementLoading(false);
      }
    },
    [labId, appliedFilters],
  );

  useEffect(() => {
    void loadMovements(movementPage);
  }, [loadMovements, movementPage]);

  const applyFilters = () => {
    setMovementPage(1);
    setAppliedFilters({ ...draftFilters });
  };

  const resetFilters = () => {
    setDraftFilters(EMPTY_FILTERS);
    setAppliedFilters(EMPTY_FILTERS);
    setMovementPage(1);
  };

  const setDraft = (key: keyof MovementFilters, value: string) =>
    setDraftFilters((prev) => ({ ...prev, [key]: value }));

  const movementTypeOptions = MOVEMENT_TYPES.map((v) => ({
    value: String(MOVEMENT_TYPE_NUM[v]),
    label: t(`inventory.movements.${v}`, v),
  }));

  const formatDate = (value: string) => date(value);

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('inventory.title')}</h1>
        <Button variant="outline" onClick={() => { setFormError(null); setMovementOpen(true); }}>
          <TrendingUp className="me-2 h-4 w-4" />
          {t('inventory.adjustStock')}
        </Button>
      </div>

      <Tabs defaultValue="stock" className="space-y-4">
        <TabsList>
          <TabsTrigger value="stock">{t('inventory.tabs.stock')}</TabsTrigger>
          <TabsTrigger value="movements">{t('inventory.tabs.movements')}</TabsTrigger>
          <TabsTrigger value="alerts">{t('inventory.tabs.alerts')}</TabsTrigger>
        </TabsList>

        {/* ---- Current stock ---- */}
        <TabsContent value="stock" className="space-y-4">
          {loading && <LoadingState />}
          {error && <ErrorState message={error} onRetry={reload} />}

          {!loading && !error && (
            <>
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <Card>
                  <CardContent className="p-4">
                    <div className="flex items-center gap-3">
                      <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-green-500/10">
                        <Package className="h-5 w-5 text-green-500" />
                      </div>
                      <div>
                        <p className="text-2xl font-bold tabular-nums">{number(inStock.length)}</p>
                        <p className="text-xs text-muted-foreground">{t('inventory.currentStock')}</p>
                      </div>
                    </div>
                  </CardContent>
                </Card>
                <Card>
                  <CardContent className="p-4">
                    <div className="flex items-center gap-3">
                      <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-amber-500/10">
                        <AlertTriangle className="h-5 w-5 text-amber-500" />
                      </div>
                      <div>
                        <p className="text-2xl font-bold tabular-nums">{number(lowStock.length)}</p>
                        <p className="text-xs text-muted-foreground">{t('inventory.lowStock')}</p>
                      </div>
                    </div>
                  </CardContent>
                </Card>
                <Card>
                  <CardContent className="p-4">
                    <div className="flex items-center gap-3">
                      <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/10">
                        <ArrowLeftRight className="h-5 w-5 text-blue-500" />
                      </div>
                      <div>
                        <p className="text-2xl font-bold tabular-nums">{money(totalStockValue)}</p>
                        <p className="text-xs text-muted-foreground">{t('inventory.stockValue')}</p>
                      </div>
                    </div>
                  </CardContent>
                </Card>
              </div>

              {materials.length === 0 ? (
                <EmptyState />
              ) : (
                <Card>
                  <CardContent className="p-0">
                    <Table>
                      <TableHeader>
                        <TableRow>
                          <TableHead>{t('common.material')}</TableHead>
                          <TableHead>{t('materials.unit')}</TableHead>
                          <TableHead className="text-end">{t('inventory.onHand')}</TableHead>
                          <TableHead className="text-end">{t('inventory.minLevel')}</TableHead>
                          <TableHead className="text-end">{t('common.unitCost')}</TableHead>
                          <TableHead className="text-end">{t('inventory.stockValue')}</TableHead>
                          <TableHead>{t('materials.status')}</TableHead>
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {materials.map((m) => (
                          <TableRow key={m.id}>
                            <TableCell className="font-medium">{m.name}</TableCell>
                            <TableCell>{m.unit || '—'}</TableCell>
                            <TableCell className="text-end tabular-nums">{number(m.stockQuantity)}</TableCell>
                            <TableCell className="text-end tabular-nums">{number(m.minStock)}</TableCell>
                            <TableCell className="text-end tabular-nums">{money(m.unitPrice)}</TableCell>
                            <TableCell className="text-end tabular-nums">{money(m.stockQuantity * m.unitPrice)}</TableCell>
                            <TableCell>
                              <Badge variant="outline" className={
                                m.status === 'out_of_stock'
                                  ? 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400'
                                  : m.status === 'low_stock'
                                    ? 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400'
                                    : 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400'
                              }>
                                {t(`materials.statuses.${m.status}`, m.status.replace('_', ' '))}
                              </Badge>
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </CardContent>
                </Card>
              )}
            </>
          )}
        </TabsContent>

        {/* ---- Movement history ---- */}
        <TabsContent value="movements" className="space-y-4">
          <Card>
            <CardContent className="p-4 space-y-3">
              <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
                <div className="space-y-1">
                  <Label>{t('common.material')}</Label>
                  <select
                    value={draftFilters.materialId}
                    onChange={(e) => setDraft('materialId', e.target.value)}
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring"
                  >
                    <option value="">{t('common.all')}</option>
                    {materials.map((m) => (
                      <option key={m.id} value={String(m.id)}>{m.name}</option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <Label>{t('common.movementType')}</Label>
                  <select
                    value={draftFilters.movementType}
                    onChange={(e) => setDraft('movementType', e.target.value)}
                    className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring"
                  >
                    <option value="">{t('common.all')}</option>
                    {movementTypeOptions.map((o) => (
                      <option key={o.value} value={o.value}>{o.label}</option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <Label>{t('inventory.fromDate')}</Label>
                  <Input type="date" value={draftFilters.from} onChange={(e) => setDraft('from', e.target.value)} />
                </div>
                <div className="space-y-1">
                  <Label>{t('inventory.toDate')}</Label>
                  <Input type="date" value={draftFilters.to} onChange={(e) => setDraft('to', e.target.value)} />
                </div>
                <div className="space-y-1">
                  <Label>{t('common.search')}</Label>
                  <Input
                    value={draftFilters.search}
                    onChange={(e) => setDraft('search', e.target.value)}
                    placeholder={t('inventory.searchMovements')}
                  />
                </div>
              </div>
              <div className="flex items-center gap-2">
                <Button size="sm" onClick={applyFilters}>{t('common.applyFilters')}</Button>
                <Button size="sm" variant="outline" onClick={resetFilters}>{t('common.resetFilters')}</Button>
              </div>
            </CardContent>
          </Card>

          {movementLoading && <LoadingState />}
          {movementError && <ErrorState message={movementError} onRetry={() => loadMovements(movementPage)} />}
          {!movementLoading && !movementError && (movementData?.items.length ?? 0) === 0 && (
            <EmptyState message={t('inventory.noMovements')} />
          )}

          {!movementLoading && !movementError && (movementData?.items.length ?? 0) > 0 && (
            <Card>
              <CardContent className="p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('common.date')}</TableHead>
                      <TableHead>{t('common.material')}</TableHead>
                      <TableHead>{t('common.movementType')}</TableHead>
                      <TableHead className="text-end">{t('common.quantity')}</TableHead>
                      <TableHead className="text-end">{t('common.unitCost')}</TableHead>
                      <TableHead className="text-end">{t('inventory.totalCost')}</TableHead>
                      <TableHead>{t('inventory.source')}</TableHead>
                      <TableHead>{t('common.reference')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {movementData!.items.map((m) => (
                      <TableRow key={m.movementID}>
                        <TableCell className="tabular-nums">{formatDate(m.movementDate)}</TableCell>
                        <TableCell className="font-medium">{m.materialName}</TableCell>
                        <TableCell>
                          <Badge variant="outline" className={MOVEMENT_BADGE[m.movementType] ?? ''}>
                            {t(`inventory.movements.${m.movementType}`, m.movementType)}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-end tabular-nums">{number(m.qty)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(m.unitCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(m.totalCost)}</TableCell>
                        <TableCell>{t(`inventory.sourceTypes.${m.sourceType}`, m.sourceType)}</TableCell>
                        <TableCell>{m.reference || m.notes || '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}

          {movementData && movementData.totalPages > 1 && (
            <div className="flex flex-wrap items-center justify-between gap-2">
              <p className="text-xs text-muted-foreground">
                {t('common.totalRecords', { count: movementData.totalCount })}
              </p>
              <div className="flex items-center gap-2">
                <Button
                  size="sm"
                  variant="outline"
                  disabled={!movementData.hasPreviousPage || movementLoading}
                  onClick={() => setMovementPage((p) => Math.max(1, p - 1))}
                >
                  {t('common.previous')}
                </Button>
                <span className="text-xs text-muted-foreground">
                  {t('common.pageInfo', { page: movementData.page, total: movementData.totalPages })}
                </span>
                <Button
                  size="sm"
                  variant="outline"
                  disabled={!movementData.hasNextPage || movementLoading}
                  onClick={() => setMovementPage((p) => p + 1)}
                >
                  {t('common.next')}
                </Button>
              </div>
            </div>
          )}
        </TabsContent>

        {/* ---- Alerts ---- */}
        <TabsContent value="alerts" className="space-y-4">
          <Card className="border-amber-200 dark:border-amber-800">
            <CardHeader>
              <CardTitle className="flex items-center gap-2 text-base text-amber-700 dark:text-amber-400">
                <AlertTriangle className="h-5 w-5" />
                {t('inventory.lowStock')}
              </CardTitle>
            </CardHeader>
            <CardContent>
              {lowStock.length === 0 ? (
                <EmptyState message={t('inventory.noAlerts')} />
              ) : (
                <div className="space-y-4">
                  {lowStock.map((m) => (
                    <div key={m.id} className="flex items-center justify-between rounded-lg border border-border p-3">
                      <div className="flex items-center gap-2">
                        <span className="text-sm font-medium">{m.name}</span>
                        <Badge variant="outline" className={m.status === 'out_of_stock' ? 'bg-red-100 text-red-700' : 'bg-amber-100 text-amber-700'}>
                          {number(m.stockQuantity)} / {number(m.minStock)}
                        </Badge>
                      </div>
                      <Badge variant="outline" className={m.status === 'out_of_stock' ? 'bg-red-100 text-red-700' : 'bg-amber-100 text-amber-700'}>
                        {t(`materials.statuses.${m.status}`, m.status.replace('_', ' '))}
                      </Badge>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>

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
