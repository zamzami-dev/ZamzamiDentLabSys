import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Trash2, Pencil } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import {
  pricingService,
  productsService,
  techniciansService,
  workStagesService,
} from '@/api/services';
import type {
  PricingBasis,
  PricingUnit,
  ProductCategoryDto,
  ProductDto,
  TechnicianPricingPolicyDto,
  TechnicianPricingPolicyPayload,
  WageType,
} from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

interface PricingData {
  policies: TechnicianPricingPolicyDto[];
  technicians: { technicianID: number; firstName: string; lastName: string }[];
  stages: { stageTypeID: number; stageName: string }[];
  products: ProductDto[];
  categories: ProductCategoryDto[];
}

export default function Pricing() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<PricingData>(async () => {
    const [policies, technicians, stages, products, categories] = await Promise.all([
      pricingService.policies(labId, { includeInactive: true }),
      techniciansService.list(labId),
      workStagesService.list(labId),
      productsService.list(labId),
      productsService.categories(labId),
    ]);
    return {
      policies,
      technicians: technicians.map((item) => ({
        technicianID: item.technicianID,
        firstName: item.firstName,
        lastName: item.lastName,
      })),
      stages: stages.map((item) => ({ stageTypeID: item.stageTypeID, stageName: item.stageName })),
      products,
      categories,
    };
  }, [labId]);

  const policies = data?.policies ?? [];
  const technicians = data?.technicians ?? [];
  const stages = data?.stages ?? [];
  const products = data?.products ?? [];
  const categories = data?.categories ?? [];

  const [policyDialog, setPolicyDialog] = useState(false);
  const [editingPolicy, setEditingPolicy] = useState<TechnicianPricingPolicyDto | null>(null);
  const [policySubmitting, setPolicySubmitting] = useState(false);
  const [policyError, setPolicyError] = useState<string | null>(null);
  const [policyDelete, setPolicyDelete] = useState<TechnicianPricingPolicyDto | null>(null);
  const [deleting, setDeleting] = useState(false);

  const technicianOptions = useMemo(
    () => technicians.map((item) => ({
      value: String(item.technicianID),
      label: `${item.firstName} ${item.lastName}`.trim(),
    })),
    [technicians],
  );
  const categoryOptions = useMemo(
    () => categories.map((item) => ({ value: String(item.categoryID), label: item.categoryName })),
    [categories],
  );
  const productOptions = useMemo(
    () => products.map((item) => ({
      value: String(item.productID),
      label: item.categoryName
        ? `${item.productName} (${item.categoryName})`
        : item.productName,
    })),
    [products],
  );
  const stageOptions = useMemo(
    () => stages.map((item) => ({ value: String(item.stageTypeID), label: item.stageName })),
    [stages],
  );
  const scopeOptions = [
    { value: 'all', label: t('pricing.scopeAll') },
    { value: 'category', label: t('pricing.scopeCategory') },
    { value: 'product', label: t('pricing.scopeProduct') },
  ];
  const wageTypeOptions = [
    { value: '1', label: t('pricing.wageTypes.percentage') },
    { value: '2', label: t('pricing.wageTypes.fixed') },
  ];
  const unitOptions = [
    { value: '1', label: t('pricing.units.perTooth') },
    { value: '2', label: t('pricing.units.perCase') },
  ];
  const basisOptions = [
    { value: '1', label: t('pricing.bases.netInvoice') },
    { value: '2', label: t('pricing.bases.listPrice') },
  ];

  const policyFields: FieldDef[] = [
    { name: 'technicianID', label: t('pricing.technician'), type: 'select', options: technicianOptions },
    { name: 'scope', label: t('pricing.scope'), type: 'select', required: true, options: scopeOptions },
    {
      name: 'productCategoryID',
      label: t('pricing.productCategory'),
      type: 'select',
      options: categoryOptions,
      visibleWhen: (values) => values.scope === 'category',
    },
    {
      name: 'productID',
      label: t('pricing.product'),
      type: 'select',
      options: productOptions,
      visibleWhen: (values) => values.scope === 'product',
    },
    { name: 'stageTypeID', label: t('pricing.stage'), type: 'select', required: true, options: stageOptions },
    { name: 'wageType', label: t('pricing.wageType'), type: 'select', required: true, options: wageTypeOptions },
    { name: 'unit', label: t('pricing.unit'), type: 'select', required: true, options: unitOptions },
    { name: 'basis', label: t('pricing.basis'), type: 'select', required: true, options: basisOptions },
    { name: 'rate', label: t('pricing.rate'), type: 'number', required: true, min: 0, step: '0.01' },
    { name: 'effectiveFrom', label: t('pricing.effectiveFrom'), type: 'date' },
    { name: 'effectiveTo', label: t('pricing.effectiveTo'), type: 'date' },
    { name: 'isActive', label: t('common.active'), type: 'checkbox' },
    { name: 'notes', label: t('common.notes'), type: 'textarea' },
  ];

  const openCreatePolicy = () => { setEditingPolicy(null); setPolicyError(null); setPolicyDialog(true); };
  const openEditPolicy = (item: TechnicianPricingPolicyDto) => { setEditingPolicy(item); setPolicyError(null); setPolicyDialog(true); };

  const submitPolicy = async (values: Record<string, unknown>) => {
    setPolicySubmitting(true);
    setPolicyError(null);
    try {
      const scope = String(values.scope ?? 'all');
      const payload: TechnicianPricingPolicyPayload = {
        technicianID: values.technicianID ? Number(values.technicianID) : null,
        productCategoryID:
          scope === 'category' && values.productCategoryID ? Number(values.productCategoryID) : null,
        productID: scope === 'product' && values.productID ? Number(values.productID) : null,
        stageTypeID: Number(values.stageTypeID),
        wageType: Number(values.wageType) as WageType,
        unit: Number(values.unit) as PricingUnit,
        basis: Number(values.basis) as PricingBasis,
        rate: Number(values.rate),
        effectiveFrom: values.effectiveFrom ? String(values.effectiveFrom) : null,
        effectiveTo: values.effectiveTo ? String(values.effectiveTo) : null,
        isActive: Boolean(values.isActive),
        notes: String(values.notes ?? '').trim() || null,
      };
      if (editingPolicy) {
        await pricingService.updatePolicy(editingPolicy.policyID, payload);
      } else {
        await pricingService.createPolicy(payload);
      }
      setPolicyDialog(false);
      await reload();
    } catch (err) {
      setPolicyError(getErrorMessage(err));
    } finally {
      setPolicySubmitting(false);
    }
  };

  const deletePolicy = async () => {
    if (!policyDelete) return;
    setDeleting(true);
    try {
      await pricingService.deletePolicy(policyDelete.policyID);
      setPolicyDelete(null);
      await reload();
    } catch (err) {
      setPolicyError(getErrorMessage(err));
    } finally {
      setDeleting(false);
    }
  };

  const typeLabel = (value: string) => {
    const map: Record<string, string> = {
      Percentage: t('pricing.wageTypes.percentage'),
      FixedAmount: t('pricing.wageTypes.fixed'),
    };
    return map[value] ?? value;
  };
  const unitLabel = (value: string) => {
    const map: Record<string, string> = {
      PerTooth: t('pricing.units.perTooth'),
      PerCase: t('pricing.units.perCase'),
    };
    return map[value] ?? value;
  };
  const basisLabel = (value: string) => {
    const map: Record<string, string> = {
      NetInvoice: t('pricing.bases.netInvoice'),
      ListPrice: t('pricing.bases.listPrice'),
    };
    return map[value] ?? value;
  };
  const priorityLabel = (priority: number) => {
    const map: Record<number, string> = {
      6: t('pricing.priorities.technicianProduct'),
      5: t('pricing.priorities.technicianCategory'),
      4: t('pricing.priorities.technician'),
      3: t('pricing.priorities.product'),
      2: t('pricing.priorities.category'),
      1: t('pricing.priorities.default'),
    };
    return map[priority] ?? t('pricing.priorities.default');
  };
  const scopeLabel = (policy: TechnicianPricingPolicyDto) =>
    policy.productName ?? policy.productCategoryName ?? t('pricing.allProducts');

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <div>
          <h1 className="text-2xl font-bold">{t('pricing.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('pricing.subtitle')}</p>
        </div>
        <Button variant="outline" onClick={() => void reload()}>{t('common.reload')}</Button>
      </div>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}

      {!loading && !error && (
        <div className="space-y-4">
          <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
            <p className="text-sm text-muted-foreground">{t('pricing.hierarchyHint')}</p>
            <Button onClick={openCreatePolicy}>
              <Plus className="w-4 h-4 mr-2" /> {t('pricing.newPolicy')}
            </Button>
          </div>

          {policies.length === 0 ? <EmptyState /> : (
            <div className="space-y-3">
              {policies.map((policy) => (
                <Card key={policy.policyID} className={cn(!policy.isActive && 'opacity-60')}>
                  <CardContent className="p-4">
                    <div className={cn('flex flex-wrap items-center gap-2', isRTL && 'flex-row-reverse')}>
                      <Badge variant={policy.priority >= 5 ? 'default' : policy.priority >= 3 ? 'secondary' : 'outline'}>
                        {priorityLabel(policy.priority)}
                      </Badge>
                      <h3 className="font-semibold">{policy.stageName}</h3>
                      <span className="text-sm text-muted-foreground">
                        {policy.technicianName ?? t('pricing.allTechnicians')}
                        {' · '}
                        {scopeLabel(policy)}
                      </span>
                      {!policy.isActive && <Badge variant="outline">{t('common.inactive')}</Badge>}
                    </div>
                    <div className={cn('mt-3 flex flex-wrap items-center gap-4 text-sm', isRTL && 'flex-row-reverse')}>
                      <span className="font-medium">
                        {typeLabel(policy.wageType)}: {policy.rate}{policy.wageType === 'Percentage' ? '%' : ''}
                      </span>
                      <span className="text-muted-foreground">{unitLabel(policy.unit)}</span>
                      <span className="text-muted-foreground">{basisLabel(policy.basis)}</span>
                      {policy.notes && <span className="text-muted-foreground">{policy.notes}</span>}
                    </div>
                    <div className={cn('mt-3 flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                      <Button variant="outline" size="sm" onClick={() => openEditPolicy(policy)}>
                        <Pencil className="w-3.5 h-3.5 mr-1" /> {t('common.edit')}
                      </Button>
                      <Button variant="destructive" size="sm" onClick={() => setPolicyDelete(policy)}>
                        <Trash2 className="w-3.5 h-3.5 mr-1" /> {t('common.delete')}
                      </Button>
                    </div>
                  </CardContent>
                </Card>
              ))}
            </div>
          )}
        </div>
      )}

      <EntityFormDialog
        open={policyDialog}
        onOpenChange={setPolicyDialog}
        title={editingPolicy ? t('pricing.editPolicy') : t('pricing.newPolicy')}
        fields={policyFields}
        initialValues={editingPolicy
          ? {
              technicianID: editingPolicy.technicianID ? String(editingPolicy.technicianID) : '',
              scope: editingPolicy.productID ? 'product' : editingPolicy.productCategoryID ? 'category' : 'all',
              productCategoryID: editingPolicy.productCategoryID ? String(editingPolicy.productCategoryID) : '',
              productID: editingPolicy.productID ? String(editingPolicy.productID) : '',
              stageTypeID: String(editingPolicy.stageTypeID),
              wageType: editingPolicy.wageType === 'FixedAmount' ? '2' : '1',
              unit: editingPolicy.unit === 'PerTooth' ? '1' : '2',
              basis: editingPolicy.basis === 'ListPrice' ? '2' : '1',
              rate: editingPolicy.rate,
              effectiveFrom: editingPolicy.effectiveFrom?.slice(0, 10) ?? '',
              effectiveTo: editingPolicy.effectiveTo?.slice(0, 10) ?? '',
              isActive: editingPolicy.isActive,
              notes: editingPolicy.notes ?? '',
            }
          : {
              technicianID: '',
              scope: 'all',
              productCategoryID: '',
              productID: '',
              stageTypeID: stages[0] ? String(stages[0].stageTypeID) : '',
              wageType: '1',
              unit: '2',
              basis: '1',
              rate: 0,
              effectiveFrom: '',
              effectiveTo: '',
              isActive: true,
              notes: '',
            }}
        onSubmit={submitPolicy}
        submitting={policySubmitting}
        error={policyError}
      />

      <ConfirmDialog
        open={Boolean(policyDelete)}
        onOpenChange={(open) => !open && setPolicyDelete(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: policyDelete?.stageName ?? '' })}
        loading={deleting}
        onConfirm={deletePolicy}
      />
    </div>
  );
}
