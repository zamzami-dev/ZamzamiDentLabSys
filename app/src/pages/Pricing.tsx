import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Calculator, Layers, Trash2, Pencil } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { pricingService, techniciansService, workStagesService } from '@/api/services';
import type {
  CaseTypeDto,
  PricingBasis,
  PricingUnit,
  TechnicianPricingPolicyDto,
  TechnicianPricingPolicyPayload,
  WageType,
} from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

interface PricingData {
  caseTypes: CaseTypeDto[];
  policies: TechnicianPricingPolicyDto[];
  technicians: { technicianID: number; firstName: string; lastName: string }[];
  stages: { stageTypeID: number; stageName: string }[];
}

export default function Pricing() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<PricingData>(async () => {
    const [caseTypes, policies, technicians, stages] = await Promise.all([
      pricingService.caseTypes(labId, true),
      pricingService.policies(labId, { includeInactive: true }),
      techniciansService.list(labId),
      workStagesService.list(labId),
    ]);
    return {
      caseTypes,
      policies,
      technicians: technicians.map((item) => ({
        technicianID: item.technicianID,
        firstName: item.firstName,
        lastName: item.lastName,
      })),
      stages: stages.map((item) => ({ stageTypeID: item.stageTypeID, stageName: item.stageName })),
    };
  }, [labId]);

  const caseTypes = data?.caseTypes ?? [];
  const policies = data?.policies ?? [];
  const technicians = data?.technicians ?? [];
  const stages = data?.stages ?? [];

  const [caseTypeDialog, setCaseTypeDialog] = useState(false);
  const [editingCaseType, setEditingCaseType] = useState<CaseTypeDto | null>(null);
  const [caseTypeSubmitting, setCaseTypeSubmitting] = useState(false);
  const [caseTypeError, setCaseTypeError] = useState<string | null>(null);
  const [caseTypeDelete, setCaseTypeDelete] = useState<CaseTypeDto | null>(null);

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
  const caseTypeOptions = useMemo(
    () => caseTypes.map((item) => ({ value: String(item.caseTypeID), label: item.name })),
    [caseTypes],
  );
  const stageOptions = useMemo(
    () => stages.map((item) => ({ value: String(item.stageTypeID), label: item.stageName })),
    [stages],
  );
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

  const caseTypeFields: FieldDef[] = [
    { name: 'name', label: t('pricing.caseTypeName'), required: true, minLength: 2, maxLength: 100 },
    { name: 'code', label: t('pricing.code'), maxLength: 20 },
    { name: 'description', label: t('pricing.description'), type: 'textarea' },
    { name: 'isActive', label: t('common.active'), type: 'checkbox' },
  ];

  const policyFields: FieldDef[] = [
    { name: 'technicianID', label: t('pricing.technician'), type: 'select', options: technicianOptions },
    { name: 'caseTypeID', label: t('pricing.caseType'), type: 'select', options: caseTypeOptions },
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

  const openCreateCaseType = () => { setEditingCaseType(null); setCaseTypeError(null); setCaseTypeDialog(true); };
  const openEditCaseType = (item: CaseTypeDto) => { setEditingCaseType(item); setCaseTypeError(null); setCaseTypeDialog(true); };
  const openCreatePolicy = () => { setEditingPolicy(null); setPolicyError(null); setPolicyDialog(true); };
  const openEditPolicy = (item: TechnicianPricingPolicyDto) => { setEditingPolicy(item); setPolicyError(null); setPolicyDialog(true); };

  const submitCaseType = async (values: Record<string, unknown>) => {
    setCaseTypeSubmitting(true);
    setCaseTypeError(null);
    try {
      const payload = {
        name: String(values.name ?? '').trim(),
        code: String(values.code ?? '').trim() || null,
        description: String(values.description ?? '').trim() || null,
        isActive: Boolean(values.isActive),
      };
      if (editingCaseType) {
        await pricingService.updateCaseType(editingCaseType.caseTypeID, payload);
      } else {
        await pricingService.createCaseType(payload);
      }
      setCaseTypeDialog(false);
      await reload();
    } catch (err) {
      setCaseTypeError(getErrorMessage(err));
    } finally {
      setCaseTypeSubmitting(false);
    }
  };

  const submitPolicy = async (values: Record<string, unknown>) => {
    setPolicySubmitting(true);
    setPolicyError(null);
    try {
      const payload: TechnicianPricingPolicyPayload = {
        technicianID: values.technicianID ? Number(values.technicianID) : null,
        caseTypeID: values.caseTypeID ? Number(values.caseTypeID) : null,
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

  const deleteCaseType = async () => {
    if (!caseTypeDelete) return;
    setDeleting(true);
    try {
      await pricingService.deleteCaseType(caseTypeDelete.caseTypeID);
      setCaseTypeDelete(null);
      await reload();
    } catch (err) {
      setCaseTypeError(getErrorMessage(err));
    } finally {
      setDeleting(false);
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
    if (priority >= 3) return t('pricing.priorities.specialized');
    if (priority === 2) return t('pricing.priorities.technician');
    return t('pricing.priorities.default');
  };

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
        <Tabs defaultValue="policies">
          <TabsList className="mb-4">
            <TabsTrigger value="policies" className="gap-2">
              <Calculator className="w-4 h-4" /> {t('pricing.tabs.policies')}
            </TabsTrigger>
            <TabsTrigger value="caseTypes" className="gap-2">
              <Layers className="w-4 h-4" /> {t('pricing.tabs.caseTypes')}
            </TabsTrigger>
          </TabsList>

          <TabsContent value="policies" className="space-y-4">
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
                        <Badge variant={policy.priority >= 3 ? 'default' : policy.priority === 2 ? 'secondary' : 'outline'}>
                          {priorityLabel(policy.priority)}
                        </Badge>
                        <h3 className="font-semibold">{policy.stageName}</h3>
                        <span className="text-sm text-muted-foreground">
                          {policy.technicianName ?? t('pricing.allTechnicians')}
                          {' · '}
                          {policy.caseTypeName ?? t('pricing.allCaseTypes')}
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
          </TabsContent>

          <TabsContent value="caseTypes" className="space-y-4">
            <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
              <p className="text-sm text-muted-foreground">{t('pricing.caseTypesHint')}</p>
              <Button onClick={openCreateCaseType}>
                <Plus className="w-4 h-4 mr-2" /> {t('pricing.newCaseType')}
              </Button>
            </div>

            {caseTypes.length === 0 ? <EmptyState /> : (
              <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
                {caseTypes.map((item) => (
                  <Card key={item.caseTypeID} className={cn(!item.isActive && 'opacity-60')}>
                    <CardHeader className="pb-2">
                      <CardTitle className="text-base flex items-center justify-between gap-2">
                        <span>{item.name}</span>
                        {item.code && <Badge variant="outline">{item.code}</Badge>}
                      </CardTitle>
                    </CardHeader>
                    <CardContent className="space-y-3">
                      {item.description && (
                        <p className="text-sm text-muted-foreground">{item.description}</p>
                      )}
                      <div className={cn('flex items-center gap-4 text-xs text-muted-foreground', isRTL && 'flex-row-reverse')}>
                        <span>{t('pricing.caseCount')}: {item.caseCount}</span>
                        <span>{t('pricing.policyCount')}: {item.policyCount}</span>
                        {!item.isActive && <Badge variant="outline">{t('common.inactive')}</Badge>}
                      </div>
                      <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
                        <Button variant="outline" size="sm" onClick={() => openEditCaseType(item)}>
                          <Pencil className="w-3.5 h-3.5 mr-1" /> {t('common.edit')}
                        </Button>
                        <Button variant="destructive" size="sm" onClick={() => setCaseTypeDelete(item)}>
                          <Trash2 className="w-3.5 h-3.5 mr-1" /> {t('common.delete')}
                        </Button>
                      </div>
                    </CardContent>
                  </Card>
                ))}
              </div>
            )}
          </TabsContent>
        </Tabs>
      )}

      <EntityFormDialog
        open={caseTypeDialog}
        onOpenChange={setCaseTypeDialog}
        title={editingCaseType ? t('pricing.editCaseType') : t('pricing.newCaseType')}
        fields={caseTypeFields}
        initialValues={editingCaseType
          ? {
              name: editingCaseType.name,
              code: editingCaseType.code ?? '',
              description: editingCaseType.description ?? '',
              isActive: editingCaseType.isActive,
            }
          : { name: '', code: '', description: '', isActive: true }}
        onSubmit={submitCaseType}
        submitting={caseTypeSubmitting}
        error={caseTypeError}
      />

      <EntityFormDialog
        open={policyDialog}
        onOpenChange={setPolicyDialog}
        title={editingPolicy ? t('pricing.editPolicy') : t('pricing.newPolicy')}
        fields={policyFields}
        initialValues={editingPolicy
          ? {
              technicianID: editingPolicy.technicianID ? String(editingPolicy.technicianID) : '',
              caseTypeID: editingPolicy.caseTypeID ? String(editingPolicy.caseTypeID) : '',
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
              caseTypeID: '',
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
        open={Boolean(caseTypeDelete)}
        onOpenChange={(open) => !open && setCaseTypeDelete(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', { name: caseTypeDelete?.name ?? '' })}
        loading={deleting}
        onConfirm={deleteCaseType}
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
