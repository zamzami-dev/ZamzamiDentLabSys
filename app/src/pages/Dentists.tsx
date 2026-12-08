import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Plus, Search, Stethoscope, Phone, Mail, Building2 } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { dentistsService, clinicsService } from '@/api/services';
import { mapDentist, mapClinic, localizedText } from '@/api/mappers';
import type { Dentist, Clinic } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Dentists() {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Dentist[]>(
    async () => (await dentistsService.list(labId)).map(mapDentist),
    [labId],
  );
  const { data: clinicsData } = useAsyncData<Clinic[]>(
    async () => (await clinicsService.list(labId)).map(mapClinic),
    [labId],
  );

  const dentists = data ?? [];
  const clinics = clinicsData ?? [];
  const clinicOptions = clinics.map((c) => ({ value: String(c.id), label: localizedText(i18n.language, c.name, c.nameAr) }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Dentist | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Dentist | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = dentists.filter(
    (d) =>
      search === '' ||
      d.name.toLowerCase().includes(search.toLowerCase()) ||
      (d.nameAr ?? '').toLowerCase().includes(search.toLowerCase()) ||
      d.specialty.toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'firstName', label: t('common.firstName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'lastName', label: t('common.lastName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'firstNameAr', label: t('common.firstNameAr'), type: 'text', maxLength: 100 },
    { name: 'lastNameAr', label: t('common.lastNameAr'), type: 'text', maxLength: 100 },
    { name: 'specialty', label: t('dentists.specialty'), type: 'text', maxLength: 100 },
    { name: 'phone', label: t('dentists.phone'), type: 'text', phone: true },
    { name: 'email', label: t('dentists.email'), type: 'text', email: true },
    { name: 'licenseNumber', label: t('common.licenseNumber'), type: 'text', maxLength: 50 },
    { name: 'clinicId', label: t('dentists.clinic'), type: 'select', options: clinicOptions },
    { name: 'isActive', label: t('dentists.status'), type: 'checkbox' },
  ];

  const openCreate = () => {
    setEditing(null);
    setFormError(null);
    setDialogOpen(true);
  };
  const openEdit = (d: Dentist) => {
    setEditing(d);
    setFormError(null);
    setDialogOpen(true);
  };

  const initialValues = editing
    ? {
        firstName: editing.name.split(' ')[0] ?? '',
        lastName: editing.name.split(' ').slice(1).join(' '),
        firstNameAr: (editing.nameAr ?? '').split(' ')[0] ?? '',
        lastNameAr: (editing.nameAr ?? '').split(' ').slice(1).join(' '),
        specialty: editing.specialty,
        phone: editing.phone,
        email: editing.email,
        licenseNumber: editing.licenseNumber,
        clinicId: String(editing.clinicId || ''),
        isActive: editing.isActive,
      }
    : {
        firstName: '',
        lastName: '',
        firstNameAr: '',
        lastNameAr: '',
        specialty: '',
        phone: '',
        email: '',
        licenseNumber: '',
        clinicId: '',
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        clinicID: values.clinicId ? Number(values.clinicId) : null,
        firstName: String(values.firstName ?? ''),
        lastName: String(values.lastName ?? ''),
        firstNameAr: values.firstNameAr ? String(values.firstNameAr) : null,
        lastNameAr: values.lastNameAr ? String(values.lastNameAr) : null,
        specialty: values.specialty ? String(values.specialty) : null,
        phone: values.phone ? String(values.phone) : null,
        email: values.email ? String(values.email) : null,
        licenseNumber: values.licenseNumber ? String(values.licenseNumber) : null,
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await dentistsService.update(editing.id, payload);
      } else {
        await dentistsService.create(payload);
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
      await dentistsService.delete(deleteTarget.id);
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
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('dentists.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 me-2" />
          {t('dentists.newDentist')}
        </Button>
      </div>

      <Card>
        <CardContent className="p-4">
          <div className="flex items-center gap-4">
            <div className="relative flex-1 max-w-sm">
              <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                placeholder={t('common.search')}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className="ps-10"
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
          {filtered.map((d) => (
            <Card key={d.id} className="hover:shadow-md transition-shadow">
              <CardContent className="p-5">
                <div className="flex items-center gap-3">
                  <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
                    <Stethoscope className="w-6 h-6 text-primary" />
                  </div>
                  <div className="text-start">
                    <h3 className="font-semibold">{localizedText(i18n.language, d.name, d.nameAr)}</h3>
                    <Badge variant="outline" className="text-xs">{d.specialty}</Badge>
                  </div>
                </div>
                <div className="mt-4 space-y-2">
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <Building2 className="w-4 h-4" />
                    <span>{d.clinicName}</span>
                  </div>
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <Phone className="w-4 h-4" />
                    <span>{d.phone}</span>
                  </div>
                  <div className="flex items-center gap-2 text-sm text-muted-foreground">
                    <Mail className="w-4 h-4" />
                    <span>{d.email}</span>
                  </div>
                </div>
                <div className="mt-4 pt-3 border-t border-border">
                  <div className="flex items-center justify-between text-sm">
                    <span className="text-muted-foreground">{t('cases.title')}</span>
                    <span className="font-semibold">{d.casesCount}</span>
                  </div>
                </div>
                <div className="flex items-center gap-2 mt-3">
                  <Button variant="outline" size="sm" onClick={() => openEdit(d)}>
                    {t('common.edit')}
                  </Button>
                  <Button variant="destructive" size="sm" onClick={() => setDeleteTarget(d)}>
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
        title={editing ? t('dentists.editDentist') : t('dentists.newDentist')}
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
