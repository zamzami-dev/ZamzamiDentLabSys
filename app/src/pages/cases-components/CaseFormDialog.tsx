import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { clinicsService, dentistsService, patientsService, productsService, pricingService, lookupsService } from '@/api/services';
import { mapClinic, mapDentist, mapPatient, mapProduct, localizedText } from '@/api/mappers';
import { PRIORITY_NUM } from '@/api/mappers';
import type { Product } from '@/types';
import type { ShadeDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ToothPicker } from '@/components/common/ToothPicker';
import { ShadeSelect } from '@/components/common/ShadeSelect';
import { Plus, XCircle } from 'lucide-react';

interface CaseItemForm {
  /** Existing case item id when editing; absent for new lines. */
  itemID?: number;
  productID: string;
  toothNumbers: string;
  shadeID: string;
  shadeNote: string;
  quantity: string;
  unitPrice: string;
}

interface CaseFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSubmit: (values: Record<string, unknown>) => void | Promise<void>;
  submitting: boolean;
  error: string | null;
  /** 'edit' keeps past due dates valid and changes the dialog title. */
  mode?: 'create' | 'edit';
  initialValues?: Record<string, unknown>;
  initialCaseItems?: CaseItemForm[];
  labId: number;
}

const emptyItem = (products: Product[]): CaseItemForm => {
  const first = products[0];
  return {
    productID: first ? String(first.id) : '',
    toothNumbers: '',
    shadeID: '',
    shadeNote: '',
    quantity: '1',
    unitPrice: first ? String(first.basePrice) : '0',
  };
};

export function CaseFormDialog({
  open,
  onOpenChange,
  onSubmit,
  submitting,
  error,
  mode = 'create',
  initialValues,
  initialCaseItems,
  labId,
}: CaseFormDialogProps) {
  const { t, i18n } = useTranslation();
  const [caseItems, setCaseItems] = useState<CaseItemForm[]>(initialCaseItems ?? []);
  const [products, setProducts] = useState<Product[]>([]);
  const [clinics, setClinics] = useState<any[]>([]);
  const [dentists, setDentists] = useState<any[]>([]);
  const [patients, setPatients] = useState<any[]>([]);
  const [caseTypes, setCaseTypes] = useState<any[]>([]);
  const [shades, setShades] = useState<ShadeDto[]>([]);
  const [loadingRefs, setLoadingRefs] = useState(true);

  // Load reference data
  useEffect(() => {
    if (!open) return;
    let mounted = true;
    Promise.all([
      clinicsService.list(labId).then((res) => res.map(mapClinic)),
      dentistsService.list(labId).then((res) => res.map(mapDentist)),
      patientsService.list(labId).then((res) => res.map(mapPatient)),
      productsService.list(labId).then((res) => res.map(mapProduct)),
      pricingService.caseTypes(labId),
      lookupsService.shades(),
    ])
      .then(([clinicsData, dentistsData, patientsData, productsData, caseTypesData, shadesData]) => {
        if (!mounted) return;
        setClinics(clinicsData);
        setDentists(dentistsData);
        setPatients(patientsData);
        setProducts(productsData);
        setCaseTypes(caseTypesData);
        setShades(shadesData);
        setLoadingRefs(false);
      })
      .catch(() => {
        if (mounted) setLoadingRefs(false);
      });
    return () => { mounted = false; };
  }, [open, labId]);

  // Initialize case items when dialog opens or products load. Existing items
  // (edit mode) are seeded from state so later reference-data renders do not
  // overwrite in-progress edits.
  useEffect(() => {
    if (!open || products.length === 0) return;
    setCaseItems((prev) => {
      if (prev.length > 0) return prev;
      return initialCaseItems && initialCaseItems.length > 0
        ? initialCaseItems
        : [emptyItem(products)];
    });
    // initialCaseItems is read on the first reference-data load only.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, products]);

  // Update item prices when product changes
  const changeItemProduct = (index: number, productID: string) => {
    const product = products.find((p) => String(p.id) === productID);
    setCaseItems((prev) =>
      prev.map((item, i) =>
        i === index ? { ...item, productID, unitPrice: product ? String(product.basePrice) : '0' } : item
      )
    );
  };

  const updateItem = (index: number, patch: Partial<CaseItemForm>) => {
    setCaseItems((prev) => prev.map((item, i) => (i === index ? { ...item, ...patch } : item)));
  };

  const addItem = () => setCaseItems((prev) => [...prev, emptyItem(products)]);

  const removeItem = (index: number) =>
    setCaseItems((prev) => (prev.length === 1 ? prev : prev.filter((_, i) => i !== index)));

  const clinicOptions = clinics.map((c) => ({ value: String(c.id), label: localizedText(i18n.language, c.name, c.nameAr) }));
  const dentistOptions = dentists.map((d) => ({ value: String(d.id), label: localizedText(i18n.language, d.name, d.nameAr) }));
  const patientOptions = patients.map((p) => ({ value: String(p.id), label: localizedText(i18n.language, p.name, p.nameAr) }));
  const caseTypeOptions = caseTypes.map((c) => ({ value: String(c.caseTypeID), label: localizedText(i18n.language, c.name, c.nameAr) }));

  const fields: FieldDef[] = [
    { name: 'clinicID', label: t('cases.clinic'), type: 'select', options: clinicOptions, required: true },
    { name: 'dentistID', label: t('cases.dentist'), type: 'select', options: dentistOptions, required: true },
    { name: 'patientID', label: t('cases.patient'), type: 'select', options: patientOptions },
    { name: 'caseTypeID', label: t('cases.caseType'), type: 'select', options: caseTypeOptions },
    { name: 'technicianWageCap', label: t('cases.wageCap'), type: 'number', min: 0, step: '0.01' },
    {
      name: 'impressionType',
      label: t('cases.impressionType'),
      type: 'text',
      maxLength: 100,
    },
    { name: 'receivedDate', label: t('cases.receivedDate'), type: 'date', dateNotFuture: true },
    { name: 'trialDate', label: t('cases.trialDate'), type: 'date' },
    {
      name: 'dueDate',
      label: t('cases.dueDate'),
      type: 'date',
      required: true,
      // Existing (possibly overdue) cases can be edited without forcing a new due date.
      dateAfterToday: mode !== 'edit',
    },
    {
      name: 'priority',
      label: t('cases.priority'),
      type: 'select',
      options: [
        { value: 'low', label: t('cases.priorities.low') },
        { value: 'normal', label: t('cases.priorities.normal') },
        { value: 'high', label: t('cases.priorities.high') },
        { value: 'urgent', label: t('cases.priorities.urgent') },
      ],
    },
    { name: 'clinicalNotes', label: t('cases.notes'), type: 'textarea', maxLength: 1000 },
    { name: 'specialInstructions', label: t('cases.specialInstructions'), type: 'textarea', maxLength: 1000 },
  ];

  const defaultValues = {
    clinicID: clinics[0] ? String(clinics[0].id) : '',
    dentistID: dentists[0] ? String(dentists[0].id) : '',
    patientID: '',
    caseTypeID: '',
    technicianWageCap: '',
    impressionType: '',
    receivedDate: new Date().toISOString().slice(0, 10),
    trialDate: '',
    dueDate: new Date().toISOString().slice(0, 10),
    priority: 'normal',
    clinicalNotes: '',
    specialInstructions: '',
  };

  const formInitialValues = { ...defaultValues, ...(initialValues ?? {}) };

  const handleSubmit = async (values: Record<string, unknown>) => {
    const invalidItem = caseItems.find(
      (item) => !item.productID || !item.toothNumbers.trim() || Number(item.quantity) <= 0,
    );
    if (invalidItem) {
      // The parent component will handle this error
      throw new Error(t('cases.itemsValidation'));
    }

    const payload = {
      clinicID: Number(values.clinicID),
      dentistID: Number(values.dentistID),
      patientID: values.patientID ? Number(values.patientID) : null,
      receivedDate: values.receivedDate ? String(values.receivedDate) : null,
      trialDate: values.trialDate ? String(values.trialDate) : null,
      dueDate: String(values.dueDate ?? ''),
      priority: PRIORITY_NUM[(values.priority ?? 'normal') as keyof typeof PRIORITY_NUM],
      clinicalNotes: values.clinicalNotes ? String(values.clinicalNotes) : null,
      specialInstructions: values.specialInstructions ? String(values.specialInstructions) : null,
      impressionType: values.impressionType ? String(values.impressionType) : null,
      patientNameFree: values.patientNameFree ? String(values.patientNameFree) : null,
      caseTypeID: values.caseTypeID ? Number(values.caseTypeID) : null,
      technicianWageCap:
        values.technicianWageCap === '' || values.technicianWageCap === null || values.technicianWageCap === undefined
          ? null
          : Number(values.technicianWageCap),
      items: caseItems.map((item) => ({
        itemID: item.itemID ?? null,
        productID: Number(item.productID),
        toothNumbers: item.toothNumbers.trim(),
        shadeID: item.shadeID ? Number(item.shadeID) : null,
        shadeNote: item.shadeNote.trim() || null,
        quantity: Number(item.quantity),
        unitPrice: Number(item.unitPrice),
      })),
    };

    await onSubmit(payload);
  };

  if (loadingRefs) {
    return (
      <EntityFormDialog
        open={open}
        onOpenChange={onOpenChange}
        title={mode === 'edit' ? t('cases.editCase') : t('cases.newCase')}
        fields={[]}
        initialValues={{}}
        onSubmit={async () => {}}
        submitting={true}
        error={null}
        contentClassName="sm:max-w-3xl"
      />
    );
  }

  return (
    <EntityFormDialog
      open={open}
      onOpenChange={onOpenChange}
      title={mode === 'edit' ? t('cases.editCase') : t('cases.newCase')}
      fields={fields}
      initialValues={formInitialValues}
      onSubmit={handleSubmit}
      submitting={submitting}
      error={error}
      contentClassName="sm:max-w-3xl"
    >
      <div className="space-y-3 border-t border-border pt-4">
        <div className="flex items-center justify-between">
          <Label className="text-sm font-medium">{t('cases.items')}</Label>
          <Button type="button" variant="outline" size="sm" onClick={addItem} disabled={submitting}>
            <Plus className="w-4 h-4 me-1" />
            {t('cases.addItem')}
          </Button>
        </div>

        {caseItems.map((item, index) => (
          <div key={index} className="grid grid-cols-2 gap-2 rounded-md border border-border p-3 md:grid-cols-6">
            <div className="col-span-2 space-y-1 md:col-span-3">
              <Label htmlFor={`item-product-${index}`} className="text-xs">{t('cases.product')}</Label>
              <select
                id={`item-product-${index}`}
                value={item.productID}
                onChange={(e) => changeItemProduct(index, e.target.value)}
                disabled={submitting}
                className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
              >
                <option value="">{t('common.select')}</option>
                {products.map((product) => (
                  <option key={product.id} value={String(product.id)}>
                    {localizedText(i18n.language, product.name, product.nameAr)}
                  </option>
                ))}
              </select>
            </div>
            <div className="space-y-1">
              <Label htmlFor={`item-qty-${index}`} className="text-xs">{t('common.quantity')}</Label>
              <input
                id={`item-qty-${index}`}
                type="number"
                min={1}
                max={255}
                value={item.quantity}
                onChange={(e) => updateItem(index, { quantity: e.target.value })}
                disabled={submitting}
                className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
              />
            </div>
            <div className="space-y-1">
              <Label htmlFor={`item-price-${index}`} className="text-xs">{t('materials.unitPrice')}</Label>
              <input
                id={`item-price-${index}`}
                type="number"
                min={0}
                step="0.01"
                value={item.unitPrice}
                onChange={(e) => updateItem(index, { unitPrice: e.target.value })}
                disabled={submitting}
                className="flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50"
              />
            </div>
            <div className="space-y-1">
              <Label htmlFor={`item-shade-${index}`} className="text-xs">{t('cases.shade')}</Label>
              <ShadeSelect
                id={`item-shade-${index}`}
                shades={shades}
                value={item.shadeID}
                placeholder={t('common.select')}
                fallbackLabel={item.shadeNote}
                disabled={submitting}
                onChange={(value, shade) =>
                  updateItem(index, { shadeID: value, shadeNote: shade?.shadeCode ?? item.shadeNote })
                }
              />
            </div>
            <div className="col-span-2 space-y-1 md:col-span-6">
              <Label className="text-xs">{t('cases.teeth')}</Label>
              <ToothPicker
                compact
                value={item.toothNumbers}
                onChange={(value) => updateItem(index, { toothNumbers: value })}
                disabled={submitting}
              />
            </div>
            <div className="col-span-2 flex justify-end md:col-span-6">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="text-destructive"
                onClick={() => removeItem(index)}
                disabled={submitting || caseItems.length === 1}
              >
                <XCircle className="w-4 h-4 me-1" />
                {t('common.delete')}
              </Button>
            </div>
          </div>
        ))}
      </div>
    </EntityFormDialog>
  );
}