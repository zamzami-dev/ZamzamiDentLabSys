import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Building2, Phone, Mail, MapPin } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { clinicsService } from '@/api/services';
import { mapClinic, PAYMENT_TERMS_NUM } from '@/api/mappers';
import type { Clinic } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

const PAYMENT_TERMS = ['Immediate', 'Net15', 'Net30', 'Net60', 'Monthly'];

export default function Clinics() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Clinic[]>(
    async () => (await clinicsService.list(labId)).map(mapClinic),
    [labId],
  );

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Clinic | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Clinic | null>(null);
  const [deleting, setDeleting] = useState(false);

  const clinics = data ?? [];
  const filtered = clinics.filter(
    (c) =>
      search === '' ||
      c.name.toLowerCase().includes(search.toLowerCase()) ||
      c.contactPerson.toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'clinicName', label: t('clinics.name'), type: 'text', required: true, minLength: 2, maxLength: 150 },
    { name: 'contactPerson', label: t('clinics.contact'), type: 'text', maxLength: 150 },
    { name: 'phone', label: t('clinics.phone'), type: 'text', phone: true },
    { name: 'email', label: t('clinics.email'), type: 'text', email: true },
    { name: 'address', label: t('clinics.address'), type: 'text', maxLength: 250 },
    { name: 'taxNumber', label: t('common.taxNumber'), type: 'text', maxLength: 50 },
    {
      name: 'paymentTerms',
      label: t('common.paymentTerms'),
      type: 'select',
      options: PAYMENT_TERMS.map((value) => ({ value, label: value })),
    },
    { name: 'creditLimit', label: t('common.creditLimit'), type: 'number', min: 0 },
    { name: 'isActive', label: t('clinics.status'), type: 'checkbox' },
  ];

  const openCreate = () => {
    setEditing(null);
    setFormError(null);
    setDialogOpen(true);
  };

  const openEdit = (clinic: Clinic) => {
    setEditing(clinic);
    setFormError(null);
    setDialogOpen(true);
  };

  const initialValues = editing
    ? {
        clinicName: editing.name,
        contactPerson: editing.contactPerson,
        phone: editing.phone,
        email: editing.email,
        address: editing.address,
        taxNumber: editing.taxNumber,
        paymentTerms: editing.paymentTerms,
        creditLimit: editing.creditLimit,
        isActive: editing.status === 'active',
      }
    : {
        clinicName: '',
        contactPerson: '',
        phone: '',
        email: '',
        address: '',
        taxNumber: '',
        paymentTerms: 'Net30',
        creditLimit: 0,
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        clinicName: String(values.clinicName ?? ''),
        contactPerson: values.contactPerson ? String(values.contactPerson) : null,
        phone: values.phone ? String(values.phone) : null,
        email: values.email ? String(values.email) : null,
        address: values.address ? String(values.address) : null,
        taxNumber: values.taxNumber ? String(values.taxNumber) : null,
        paymentTerms: PAYMENT_TERMS_NUM[String(values.paymentTerms ?? 'Net30')] ?? PAYMENT_TERMS_NUM.Net30,
        creditLimit: Number(values.creditLimit ?? 0),
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await clinicsService.update(editing.id, payload);
      } else {
        await clinicsService.create(payload);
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
      await clinicsService.delete(deleteTarget.id);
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
        <h1 className="text-2xl font-bold">{t('clinics.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('clinics.newClinic')}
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
          {filtered.map((clinic) => (
            <Card key={clinic.id} className="hover:shadow-md transition-shadow">
              <CardContent className="p-5">
                <div className={cn('flex items-start justify-between', isRTL && 'flex-row-reverse')}>
                  <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                    <div className="w-10 h-10 rounded-lg bg-primary/10 flex items-center justify-center">
                      <Building2 className="w-5 h-5 text-primary" />
                    </div>
                    <div className={isRTL ? 'text-right' : ''}>
                      <h3 className="font-semibold">{clinic.name}</h3>
                      <p className="text-sm text-muted-foreground">{clinic.contactPerson}</p>
                    </div>
                  </div>
                  <Badge variant={clinic.status === 'active' ? 'default' : 'secondary'}>
                    {t(`clinics.${clinic.status}`)}
                  </Badge>
                </div>

                <div className="mt-4 space-y-2">
                  <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <Phone className="w-4 h-4" />
                    <span>{clinic.phone}</span>
                  </div>
                  <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <Mail className="w-4 h-4" />
                    <span>{clinic.email}</span>
                  </div>
                  <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <MapPin className="w-4 h-4" />
                    <span>{clinic.address}{clinic.city ? `, ${clinic.city}` : ''}</span>
                  </div>
                </div>

                <div className="mt-4 pt-3 border-t border-border">
                  <div className={cn('flex items-center justify-between text-sm', isRTL && 'flex-row-reverse')}>
                    <span className="text-muted-foreground">{t('cases.title')}</span>
                    <span className="font-semibold">{clinic.casesCount}</span>
                  </div>
                </div>

                <div className={cn('flex items-center gap-2 mt-3', isRTL && 'flex-row-reverse')}>
                  <Button variant="outline" size="sm" onClick={() => openEdit(clinic)}>
                    {t('common.edit')}
                  </Button>
                  <Button
                    variant="destructive"
                    size="sm"
                    onClick={() => setDeleteTarget(clinic)}
                  >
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
        title={editing ? t('clinics.editClinic') : t('clinics.newClinic')}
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
