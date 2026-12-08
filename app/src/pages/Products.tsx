import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { useFormat } from '@/hooks/useFormat';
import { Plus, Search, Package, Trash2, Pencil, Layers, Workflow } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { inventoryService, productsService, unitsService, workStagesService } from '@/api/services';
import { mapMaterial, mapProduct, localizedText } from '@/api/mappers';
import type { Material, Product } from '@/types';
import type { ProductCategoryDto, ProductMaterialDto, SaveProductStageItem, UnitDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Products() {
  const { t, i18n } = useTranslation();
  const { money } = useFormat();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Product[]>(
    async () => (await productsService.list(labId)).map(mapProduct),
    [labId],
  );
  const { data: categories, reload: reloadCategories } = useAsyncData<ProductCategoryDto[]>(
    async () => await productsService.categories(labId),
    [labId],
  );
  const { data: units, reload: reloadUnits } = useAsyncData<UnitDto[]>(
    async () => await unitsService.list(labId),
    [labId],
  );
  const { data: materialData } = useAsyncData<Material[]>(
    async () => (await inventoryService.materials(labId)).map(mapMaterial),
    [labId],
  );
  const { data: workStageData } = useAsyncData(
    async () => await workStagesService.list(labId),
    [labId],
  );

  const products = data ?? [];
  const materials = materialData ?? [];
  const workStages = workStageData ?? [];
  const categoryOptions = (categories ?? []).map((c) => ({
    value: String(c.categoryID),
    label: localizedText(i18n.language, c.categoryName, c.categoryNameAr),
  }));
  const unitOptions = (units ?? []).map((u) => ({
    value: String(u.unitID),
    label: `${localizedText(i18n.language, u.name, u.nameAr)}${u.symbol ? ` (${u.symbol})` : ''}`,
  }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Product | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Product | null>(null);
  const [deleting, setDeleting] = useState(false);

  // Category state
  const [categoryDialogOpen, setCategoryDialogOpen] = useState(false);
  const [editingCategory, setEditingCategory] = useState<ProductCategoryDto | null>(null);
  const [categorySubmitting, setCategorySubmitting] = useState(false);
  const [categoryError, setCategoryError] = useState<string | null>(null);
  const [categoryDeleteTarget, setCategoryDeleteTarget] = useState<ProductCategoryDto | null>(null);
  const [categoryDeleting, setCategoryDeleting] = useState(false);

  // Unit state
  const [unitDialogOpen, setUnitDialogOpen] = useState(false);
  const [editingUnit, setEditingUnit] = useState<UnitDto | null>(null);
  const [unitSubmitting, setUnitSubmitting] = useState(false);
  const [unitError, setUnitError] = useState<string | null>(null);
  const [unitDeleteTarget, setUnitDeleteTarget] = useState<UnitDto | null>(null);
  const [unitDeleting, setUnitDeleting] = useState(false);

  // BOM state
  const [bomProduct, setBomProduct] = useState<Product | null>(null);
  const [bomLines, setBomLines] = useState<ProductMaterialDto[]>([]);
  const [bomLoading, setBomLoading] = useState(false);
  const [bomError, setBomError] = useState<string | null>(null);
  const [bomSubmitting, setBomSubmitting] = useState(false);
  const [bomEditingLine, setBomEditingLine] = useState<ProductMaterialDto | null>(null);
  const [bomMaterialID, setBomMaterialID] = useState('');
  const [bomQty, setBomQty] = useState('1');
  const [bomNotes, setBomNotes] = useState('');
  const [bomDeleteTarget, setBomDeleteTarget] = useState<ProductMaterialDto | null>(null);
  const [bomDeleting, setBomDeleting] = useState(false);

  // Product routing (stages) state
  const [routeProduct, setRouteProduct] = useState<Product | null>(null);
  const [routeRows, setRouteRows] = useState<SaveProductStageItem[]>([]);
  const [routeLoading, setRouteLoading] = useState(false);
  const [routeSubmitting, setRouteSubmitting] = useState(false);
  const [routeError, setRouteError] = useState<string | null>(null);

  const filtered = products.filter(
    (p) =>
      search === '' ||
      p.name.toLowerCase().includes(search.toLowerCase()) ||
      (p.nameAr ?? '').toLowerCase().includes(search.toLowerCase()) ||
      (p.categoryName ?? '').toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'productCode', label: t('common.productCode'), type: 'text', required: true, minLength: 1, maxLength: 50 },
    { name: 'productName', label: t('products.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'productNameAr', label: t('products.nameAr'), type: 'text', maxLength: 150 },
    { name: 'categoryID', label: t('products.category'), type: 'select', options: categoryOptions },
    { name: 'unitID', label: t('products.unit'), type: 'select', options: unitOptions },
    { name: 'material', label: t('common.material'), type: 'text', maxLength: 100 },
    { name: 'basePrice', label: t('products.basePrice'), type: 'number', required: true, min: 0 },
    { name: 'turnaroundDays', label: t('common.turnaroundDays'), type: 'number', min: 0, max: 255 },
    { name: 'requiresShade', label: t('common.requiresShade'), type: 'checkbox' },
    { name: 'isActive', label: t('products.status'), type: 'checkbox' },
  ];

  const categoryFields: FieldDef[] = [
    { name: 'categoryName', label: t('products.categoryName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'categoryNameAr', label: t('products.categoryNameAr'), type: 'text', maxLength: 100 },
    { name: 'description', label: t('common.description'), type: 'textarea', maxLength: 300 },
  ];

  const unitFields: FieldDef[] = [
    { name: 'name', label: t('units.name'), type: 'text', required: true, maxLength: 100 },
    { name: 'nameAr', label: t('units.nameAr'), type: 'text', maxLength: 100 },
    { name: 'symbol', label: t('units.symbol'), type: 'text', maxLength: 20 },
    { name: 'isActive', label: t('common.active'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (p: Product) => { setEditing(p); setFormError(null); setDialogOpen(true); };

  const productInitialValues = editing
    ? {
        productCode: editing.productCode,
        productName: editing.name,
        productNameAr: editing.nameAr ?? '',
        categoryID: editing.categoryId ? String(editing.categoryId) : '',
        unitID: editing.unitId ? String(editing.unitId) : '',
        material: editing.description,
        basePrice: editing.basePrice,
        turnaroundDays: editing.turnaroundDays,
        requiresShade: editing.requiresShade,
        isActive: editing.status === 'active',
      }
    : {
        productCode: '',
        productName: '',
        productNameAr: '',
        categoryID: '',
        unitID: '',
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
        unitID: values.unitID ? Number(values.unitID) : null,
        productCode: String(values.productCode ?? ''),
        productName: String(values.productName ?? ''),
        productNameAr: values.productNameAr ? String(values.productNameAr) : null,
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

  // ---- Category handlers ----
  const openCreateCategory = () => { setEditingCategory(null); setCategoryError(null); setCategoryDialogOpen(true); };
  const openEditCategory = (c: ProductCategoryDto) => { setEditingCategory(c); setCategoryError(null); setCategoryDialogOpen(true); };

  const handleCategorySubmit = async (values: Record<string, unknown>) => {
    setCategorySubmitting(true);
    setCategoryError(null);
    try {
      const payload = {
        categoryName: String(values.categoryName ?? ''),
        categoryNameAr: values.categoryNameAr ? String(values.categoryNameAr) : null,
        description: values.description ? String(values.description) : null,
      };
      if (editingCategory) {
        await productsService.updateCategory(editingCategory.categoryID, payload);
      } else {
        await productsService.createCategory(payload);
      }
      setCategoryDialogOpen(false);
      await Promise.all([reloadCategories(), reload()]);
    } catch (err) {
      setCategoryError(getErrorMessage(err));
    } finally {
      setCategorySubmitting(false);
    }
  };

  const handleCategoryDelete = async () => {
    if (!categoryDeleteTarget) return;
    setCategoryDeleting(true);
    try {
      await productsService.deleteCategory(categoryDeleteTarget.categoryID);
      setCategoryDeleteTarget(null);
      await Promise.all([reloadCategories(), reload()]);
    } catch (err) {
      setCategoryError(getErrorMessage(err));
    } finally {
      setCategoryDeleting(false);
    }
  };

  // ---- Unit handlers ----
  const openCreateUnit = () => { setEditingUnit(null); setUnitError(null); setUnitDialogOpen(true); };
  const openEditUnit = (u: UnitDto) => { setEditingUnit(u); setUnitError(null); setUnitDialogOpen(true); };

  const handleUnitSubmit = async (values: Record<string, unknown>) => {
    setUnitSubmitting(true);
    setUnitError(null);
    try {
      const payload = {
        name: String(values.name ?? ''),
        nameAr: values.nameAr ? String(values.nameAr) : null,
        symbol: values.symbol ? String(values.symbol) : '',
        isActive: Boolean(values.isActive),
      };
      if (editingUnit) {
        await unitsService.update(editingUnit.unitID, payload);
      } else {
        await unitsService.create(payload);
      }
      setUnitDialogOpen(false);
      await Promise.all([reloadUnits(), reload()]);
    } catch (err) {
      setUnitError(getErrorMessage(err));
    } finally {
      setUnitSubmitting(false);
    }
  };

  const handleUnitDelete = async () => {
    if (!unitDeleteTarget) return;
    setUnitDeleting(true);
    try {
      await unitsService.delete(unitDeleteTarget.unitID);
      setUnitDeleteTarget(null);
      await Promise.all([reloadUnits(), reload()]);
    } catch (err) {
      setUnitError(getErrorMessage(err));
    } finally {
      setUnitDeleting(false);
    }
  };

  // ---- BOM handlers ----
  const loadBom = async (productId: number) => {
    setBomLoading(true);
    setBomError(null);
    try {
      setBomLines(await productsService.bom(productId));
    } catch (err) {
      setBomError(getErrorMessage(err));
    } finally {
      setBomLoading(false);
    }
  };

  const openBom = (p: Product) => {
    setBomProduct(p);
    resetBomForm();
    void loadBom(p.id);
  };

  const resetBomForm = () => {
    setBomEditingLine(null);
    setBomMaterialID('');
    setBomQty('1');
    setBomNotes('');
    setBomError(null);
  };

  const startEditBomLine = (line: ProductMaterialDto) => {
    setBomEditingLine(line);
    setBomMaterialID(line.materialID ? String(line.materialID) : '');
    setBomQty(String(line.qtyPerUnit));
    setBomNotes(line.notes ?? '');
  };

  const handleBomSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!bomProduct) return;
    if (!bomMaterialID) {
      setBomError(t('validation.required', { field: t('common.material') }));
      return;
    }
    const qty = Number(bomQty);
    if (!Number.isFinite(qty) || qty <= 0) {
      setBomError(t('validation.min', { field: t('products.bom.qtyPerUnit'), min: 0.001 }));
      return;
    }

    setBomSubmitting(true);
    setBomError(null);
    try {
      const payload = {
        materialID: Number(bomMaterialID),
        qtyPerUnit: qty,
        notes: bomNotes ? bomNotes : null,
      };
      if (bomEditingLine) {
        await productsService.updateBomLine(bomProduct.id, bomEditingLine.id, payload);
      } else {
        await productsService.addBomLine(bomProduct.id, payload);
      }
      resetBomForm();
      await Promise.all([loadBom(bomProduct.id), reload()]);
    } catch (err) {
      setBomError(getErrorMessage(err));
    } finally {
      setBomSubmitting(false);
    }
  };

  const handleBomDelete = async () => {
    if (!bomProduct || !bomDeleteTarget) return;
    setBomDeleting(true);
    try {
      await productsService.deleteBomLine(bomProduct.id, bomDeleteTarget.id);
      setBomDeleteTarget(null);
      await Promise.all([loadBom(bomProduct.id), reload()]);
    } catch (err) {
      setBomError(getErrorMessage(err));
    } finally {
      setBomDeleting(false);
    }
  };

  const bomTotal = bomLines.reduce((sum, line) => sum + line.lineCost, 0);

  const openRoute = async (p: Product) => {
    setRouteProduct(p);
    setRouteError(null);
    setRouteLoading(true);
    try {
      const existing = await productsService.stages(p.id);
      setRouteRows(existing.map((s) => ({
        stageTypeID: s.stageTypeID,
        sortOrder: s.sortOrder,
        isRequired: s.isRequired,
      })));
    } catch (err) {
      setRouteError(getErrorMessage(err));
    } finally {
      setRouteLoading(false);
    }
  };

  const addRouteRow = () => {
    const next = workStages.find((s) => !routeRows.some((r) => r.stageTypeID === s.stageTypeID));
    if (!next) return;
    setRouteRows((prev) => [...prev, {
      stageTypeID: next.stageTypeID,
      sortOrder: prev.length + 1,
      isRequired: true,
    }]);
  };

  const moveRouteRow = (index: number, direction: -1 | 1) => {
    setRouteRows((prev) => {
      const target = index + direction;
      if (target < 0 || target >= prev.length) return prev;
      const next = [...prev];
      [next[index], next[target]] = [next[target], next[index]];
      return next.map((row, i) => ({ ...row, sortOrder: i + 1 }));
    });
  };

  const removeRouteRow = (index: number) => {
    setRouteRows((prev) => prev
      .filter((_, i) => i !== index)
      .map((row, i) => ({ ...row, sortOrder: i + 1 })));
  };

  const saveRoute = async () => {
    if (!routeProduct) return;
    setRouteSubmitting(true);
    setRouteError(null);
    try {
      await productsService.saveStages(routeProduct.id, routeRows.map((row, i) => ({
        ...row,
        sortOrder: i + 1,
      })));
      setRouteProduct(null);
    } catch (err) {
      setRouteError(getErrorMessage(err));
    } finally {
      setRouteSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('products.title')}</h1>
      </div>

      <Tabs defaultValue="products" className="space-y-4">
        <TabsList>
          <TabsTrigger value="products">{t('products.tabs.products')}</TabsTrigger>
          <TabsTrigger value="categories">{t('products.tabs.categories')}</TabsTrigger>
          <TabsTrigger value="units">{t('products.tabs.units')}</TabsTrigger>
        </TabsList>

        <TabsContent value="products" className="space-y-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-4">
              <div className="relative w-72">
                <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  placeholder={t('common.search')}
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="ps-10"
                />
              </div>
            </div>
            <Button onClick={openCreate}>
              <Plus className="w-4 h-4 me-2" />
              {t('products.newProduct')}
            </Button>
          </div>

          {loading && <LoadingState />}
          {error && <ErrorState message={error} onRetry={reload} />}
          {!loading && !error && filtered.length === 0 && <EmptyState />}

          {!loading && !error && filtered.length > 0 && (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
              {filtered.map((p) => (
                <Card key={p.id} className="hover:shadow-md transition-shadow">
                  <CardContent className="p-5">
                    <div className="flex items-start justify-between">
                      <div className="flex items-center gap-3">
                        <div className="w-10 h-10 rounded-lg bg-primary/10 flex items-center justify-center">
                          <Package className="w-5 h-5 text-primary" />
                        </div>
                        <div>
                          <h3 className="font-semibold">{localizedText(i18n.language, p.name, p.nameAr)}</h3>
                          <Badge variant="outline" className="text-xs">{localizedText(i18n.language, p.categoryName || p.category, p.categoryNameAr)}</Badge>
                        </div>
                      </div>
                      <Badge variant={p.status === 'active' ? 'default' : 'secondary'}>{t(`products.${p.status}`)}</Badge>
                    </div>
                    <p className="mt-3 text-sm text-muted-foreground">{p.description}</p>
                    <div className="mt-3 flex flex-wrap gap-2 text-xs text-muted-foreground">
                      <span>{t('products.unit')}: {p.unitName || '—'}</span>
                      <span>·</span>
                      <span>{t('products.materialCost')}: <span className="tabular-nums">{money(p.materialCost ?? 0)}</span></span>
                    </div>
                    <div className="mt-4 pt-3 border-t border-border">
                      <div className="flex items-center justify-between">
                        <span className="text-sm text-muted-foreground">{t('products.basePrice')}</span>
                        <span className="text-lg font-semibold tabular-nums">{money(p.basePrice)}</span>
                      </div>
                    </div>
                    <div className="mt-3 flex flex-wrap items-center gap-2">
                      <Button variant="outline" size="sm" onClick={() => openBom(p)}>
                        <Layers className="w-4 h-4 me-1" />
                        {t('products.bom.manage')}
                      </Button>
                      <Button variant="outline" size="sm" onClick={() => void openRoute(p)}>
                        <Workflow className="w-4 h-4 me-1" />
                        {t('products.stages.manage')}
                      </Button>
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
        </TabsContent>

        <TabsContent value="categories" className="space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">{t('products.tabs.categories')}</h2>
            <Button onClick={openCreateCategory}>
              <Plus className="w-4 h-4 me-2" />
              {t('products.newCategory')}
            </Button>
          </div>
          {categoryError && <ErrorState message={categoryError} />}
          {(categories ?? []).length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardContent className="p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('products.categoryName')}</TableHead>
                      <TableHead>{t('common.description')}</TableHead>
                      <TableHead>{t('products.productCount')}</TableHead>
                      <TableHead>{t('common.actions')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {(categories ?? []).map((c) => (
                      <TableRow key={c.categoryID}>
                        <TableCell className="font-medium">{localizedText(i18n.language, c.categoryName, c.categoryNameAr)}</TableCell>
                        <TableCell>{c.description ?? '—'}</TableCell>
                        <TableCell>{c.productCount}</TableCell>
                        <TableCell>
                          <div className="flex items-center gap-1">
                            <Button variant="ghost" size="sm" onClick={() => openEditCategory(c)}>
                              <Pencil className="w-4 h-4" />
                            </Button>
                            <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setCategoryDeleteTarget(c)}>
                              <Trash2 className="w-4 h-4" />
                            </Button>
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>

        <TabsContent value="units" className="space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">{t('products.tabs.units')}</h2>
            <Button onClick={openCreateUnit}>
              <Plus className="w-4 h-4 me-2" />
              {t('units.newUnit')}
            </Button>
          </div>
          {unitError && <ErrorState message={unitError} />}
          {(units ?? []).length === 0 ? (
            <EmptyState />
          ) : (
            <Card>
              <CardContent className="p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('units.name')}</TableHead>
                      <TableHead>{t('units.symbol')}</TableHead>
                      <TableHead>{t('units.usage')}</TableHead>
                      <TableHead>{t('common.status')}</TableHead>
                      <TableHead>{t('common.actions')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {(units ?? []).map((u) => (
                      <TableRow key={u.unitID}>
                        <TableCell className="font-medium">{localizedText(i18n.language, u.name, u.nameAr)}</TableCell>
                        <TableCell>{u.symbol || '—'}</TableCell>
                        <TableCell>{u.usageCount}</TableCell>
                        <TableCell>
                          <Badge variant={u.isActive ? 'default' : 'secondary'}>
                            {u.isActive ? t('common.active') : t('common.inactive')}
                          </Badge>
                        </TableCell>
                        <TableCell>
                          <div className="flex items-center gap-1">
                            <Button variant="ghost" size="sm" onClick={() => openEditUnit(u)}>
                              <Pencil className="w-4 h-4" />
                            </Button>
                            <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setUnitDeleteTarget(u)}>
                              <Trash2 className="w-4 h-4" />
                            </Button>
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </TabsContent>
      </Tabs>

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('products.editProduct') : t('products.newProduct')}
        fields={fields}
        initialValues={productInitialValues}
        onSubmit={handleSubmit}
        submitting={submitting}
        error={formError}
      />

      <EntityFormDialog
        open={categoryDialogOpen}
        onOpenChange={setCategoryDialogOpen}
        title={editingCategory ? t('products.editCategory') : t('products.newCategory')}
        fields={categoryFields}
        initialValues={{
          categoryName: editingCategory?.categoryName ?? '',
          categoryNameAr: editingCategory?.categoryNameAr ?? '',
          description: editingCategory?.description ?? '',
        }}
        onSubmit={handleCategorySubmit}
        submitting={categorySubmitting}
        error={categoryError}
      />

      <EntityFormDialog
        open={unitDialogOpen}
        onOpenChange={setUnitDialogOpen}
        title={editingUnit ? t('units.editUnit') : t('units.newUnit')}
        fields={unitFields}
        initialValues={{
          name: editingUnit?.name ?? '',
          nameAr: editingUnit?.nameAr ?? '',
          symbol: editingUnit?.symbol ?? '',
          isActive: editingUnit?.isActive ?? true,
        }}
        onSubmit={handleUnitSubmit}
        submitting={unitSubmitting}
        error={unitError}
      />

      <Dialog open={Boolean(bomProduct)} onOpenChange={(open) => !open && setBomProduct(null)}>
        <DialogContent className="sm:max-w-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>
              {t('products.bom.title')} — {bomProduct?.name}
            </DialogTitle>
          </DialogHeader>

          <form onSubmit={handleBomSubmit} className="grid grid-cols-1 md:grid-cols-3 gap-3 items-end border border-border rounded-lg p-3">
            <div className="space-y-1">
              <Label>{t('common.material')}</Label>
              <select
                value={bomMaterialID}
                onChange={(e) => setBomMaterialID(e.target.value)}
                disabled={bomSubmitting}
                className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
              >
                <option value="">{t('common.select')}</option>
                {materials.map((m) => (
                  <option key={m.id} value={String(m.id)}>
                    {m.name} ({m.unit})
                  </option>
                ))}
              </select>
            </div>
            <div className="space-y-1">
              <Label>{t('products.bom.qtyPerUnit')}</Label>
              <Input
                type="number"
                min={0.001}
                step={0.001}
                value={bomQty}
                onChange={(e) => setBomQty(e.target.value)}
                disabled={bomSubmitting}
              />
            </div>
            <div className="space-y-1">
              <Label>{t('common.notes')}</Label>
              <Input
                value={bomNotes}
                onChange={(e) => setBomNotes(e.target.value)}
                disabled={bomSubmitting}
                maxLength={300}
              />
            </div>
            <div className="flex items-center gap-2 md:col-span-3">
              <Button type="submit" disabled={bomSubmitting}>
                {bomEditingLine ? t('common.save') : t('common.add')}
              </Button>
              {bomEditingLine && (
                <Button type="button" variant="outline" onClick={resetBomForm} disabled={bomSubmitting}>
                  {t('common.cancel')}
                </Button>
              )}
            </div>
          </form>

          {bomError && <ErrorState message={bomError} />}
          {bomLoading && <LoadingState />}
          {!bomLoading && bomLines.length === 0 && <EmptyState message={t('products.bom.empty')} />}
          {!bomLoading && bomLines.length > 0 && (
            <Card>
              <CardContent className="p-0">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>{t('common.material')}</TableHead>
                      <TableHead>{t('products.bom.qtyPerUnit')}</TableHead>
                      <TableHead>{t('common.unitCost')}</TableHead>
                      <TableHead>{t('products.bom.lineCost')}</TableHead>
                      <TableHead>{t('common.actions')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {bomLines.map((line) => (
                      <TableRow key={line.id}>
                        <TableCell className="font-medium">{line.materialName ?? '—'}</TableCell>
                        <TableCell>{line.qtyPerUnit} {line.unit ?? ''}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(line.unitCost)}</TableCell>
                        <TableCell className="text-end tabular-nums">{money(line.lineCost)}</TableCell>
                        <TableCell>
                          <div className="flex items-center gap-1">
                            <Button variant="ghost" size="sm" onClick={() => startEditBomLine(line)}>
                              <Pencil className="w-4 h-4" />
                            </Button>
                            <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setBomDeleteTarget(line)}>
                              <Trash2 className="w-4 h-4" />
                            </Button>
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                    <TableRow>
                      <TableCell colSpan={3} className="text-end font-semibold">{t('products.bom.total')}</TableCell>
                      <TableCell className="text-end font-semibold tabular-nums">{money(bomTotal)}</TableCell>
                      <TableCell />
                    </TableRow>
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          )}
        </DialogContent>
      </Dialog>

      <Dialog open={Boolean(routeProduct)} onOpenChange={(open) => !open && setRouteProduct(null)}>
        <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>
              {t('products.stages.title')} — {routeProduct?.name}
            </DialogTitle>
          </DialogHeader>

          <p className="text-sm text-muted-foreground">{t('products.stages.hint')}</p>
          {routeError && <ErrorState message={routeError} />}

          {routeLoading ? <LoadingState /> : (
            <div className="space-y-2">
              {routeRows.length === 0 && <EmptyState message={t('products.stages.empty')} />}
              {routeRows.map((row, index) => (
                <div key={`${row.stageTypeID}-${index}`} className="flex items-center gap-2">
                  <span className="w-6 text-sm text-muted-foreground">{index + 1}</span>
                  <select
                    value={row.stageTypeID}
                    onChange={(e) => setRouteRows((prev) => prev.map((item, i) =>
                      i === index ? { ...item, stageTypeID: Number(e.target.value) } : item))}
                    disabled={routeSubmitting}
                    className="flex h-9 flex-1 rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
                  >
                    {workStages.map((stage) => (
                      <option
                        key={stage.stageTypeID}
                        value={stage.stageTypeID}
                        disabled={routeRows.some((r, i) => i !== index && r.stageTypeID === stage.stageTypeID)}
                      >
                        {stage.stageName}
                      </option>
                    ))}
                  </select>
                  <Button variant="ghost" size="sm" onClick={() => moveRouteRow(index, -1)} disabled={index === 0}>↑</Button>
                  <Button variant="ghost" size="sm" onClick={() => moveRouteRow(index, 1)} disabled={index === routeRows.length - 1}>↓</Button>
                  <Button variant="ghost" size="sm" className="text-destructive" onClick={() => removeRouteRow(index)}>
                    <Trash2 className="w-4 h-4" />
                  </Button>
                </div>
              ))}
              <Button
                variant="outline"
                size="sm"
                onClick={addRouteRow}
                disabled={routeRows.length >= workStages.length}
              >
                <Plus className="w-4 h-4 me-1" />
                {t('products.stages.add')}
              </Button>
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" onClick={() => setRouteProduct(null)} disabled={routeSubmitting}>
              {t('common.cancel')}
            </Button>
            <Button onClick={() => void saveRoute()} disabled={routeSubmitting || routeLoading}>
              {t('common.save')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: deleteTarget?.name ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />

      <ConfirmDialog
        open={Boolean(categoryDeleteTarget)}
        onOpenChange={(open) => !open && setCategoryDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: categoryDeleteTarget?.categoryName ?? '' })}
        loading={categoryDeleting}
        onConfirm={handleCategoryDelete}
      />

      <ConfirmDialog
        open={Boolean(unitDeleteTarget)}
        onOpenChange={(open) => !open && setUnitDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: unitDeleteTarget?.name ?? '' })}
        loading={unitDeleting}
        onConfirm={handleUnitDelete}
      />

      <ConfirmDialog
        open={Boolean(bomDeleteTarget)}
        onOpenChange={(open) => !open && setBomDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: bomDeleteTarget?.materialName ?? '' })}
        loading={bomDeleting}
        onConfirm={handleBomDelete}
      />
    </div>
  );
}
