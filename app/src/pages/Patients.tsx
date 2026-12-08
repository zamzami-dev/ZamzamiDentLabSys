import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { Plus, Search, User } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { patientsService, clinicsService } from '@/api/services';
import { mapPatient, mapClinic, GENDER_NUM, localizedText } from '@/api/mappers';
import type { Patient, Clinic } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Patients() {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Patient[]>(
    async () => (await patientsService.list(labId)).map(mapPatient),
    [labId],
  );
  const { data: clinicsData } = useAsyncData<Clinic[]>(
    async () => (await clinicsService.list(labId)).map(mapClinic),
    [labId],
  );

  const patients = data ?? [];
  const clinics = clinicsData ?? [];
  const clinicOptions = clinics.map((c) => ({ value: String(c.id), label: localizedText(i18n.language, c.name, c.nameAr) }));

  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Patient | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Patient | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = patients.filter(
    (p) => search === '' || p.name.toLowerCase().includes(search.toLowerCase()) ||
      (p.nameAr ?? '').toLowerCase().includes(search.toLowerCase()) || p.phone.includes(search),
  );

  const fields: FieldDef[] = [
    { name: 'firstName', label: t('patients.name').replace(' Name', '') || 'First Name', type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'lastName', label: t('common.lastName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'firstNameAr', label: t('common.firstNameAr'), type: 'text', maxLength: 100 },
    { name: 'lastNameAr', label: t('common.lastNameAr'), type: 'text', maxLength: 100 },
    { name: 'clinicId', label: t('clinics.title'), type: 'select', options: clinicOptions },
    { name: 'gender', label: t('patients.gender'), type: 'select', options: [
      { value: 'male', label: t('patients.male') },
      { value: 'female', label: t('patients.female') },
      { value: 'other', label: t('common.other') },
    ] },
    { name: 'dateOfBirth', label: t('patients.age') + ' (DOB)', type: 'date', dateNotFuture: true },
    { name: 'phone', label: t('patients.phone'), type: 'text', phone: true },
    { name: 'notes', label: t('cases.notes'), type: 'textarea', maxLength: 1000 },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (p: Patient) => { setEditing(p); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        firstName: editing.name.split(' ')[0] ?? '',
        lastName: editing.name.split(' ').slice(1).join(' '),
        firstNameAr: (editing.nameAr ?? '').split(' ')[0] ?? '',
        lastNameAr: (editing.nameAr ?? '').split(' ').slice(1).join(' '),
        clinicId: String(editing.clinicId || ''),
        gender: editing.gender,
        dateOfBirth: editing.dateOfBirth,
        phone: editing.phone,
        notes: editing.notes,
      }
    : {
        firstName: '',
        lastName: '',
        firstNameAr: '',
        lastNameAr: '',
        clinicId: '',
        gender: 'male',
        dateOfBirth: '',
        phone: '',
        notes: '',
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const gender = String(values.gender ?? 'male') as Patient['gender'];
      const payload = {
        clinicID: values.clinicId ? Number(values.clinicId) : null,
        firstName: String(values.firstName ?? ''),
        lastName: String(values.lastName ?? ''),
        firstNameAr: values.firstNameAr ? String(values.firstNameAr) : null,
        lastNameAr: values.lastNameAr ? String(values.lastNameAr) : null,
        dateOfBirth: values.dateOfBirth ? String(values.dateOfBirth) : null,
        gender: GENDER_NUM[gender],
        phone: values.phone ? String(values.phone) : null,
        notes: values.notes ? String(values.notes) : null,
      };
      if (editing) {
        await patientsService.update(editing.id, payload);
      } else {
        await patientsService.create(payload);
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
      await patientsService.delete(deleteTarget.id);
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
        <h1 className="text-2xl font-bold">{t('patients.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 me-2" />
          {t('patients.newPatient')}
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
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="text-start">{t('patients.name')}</TableHead>
                  <TableHead className="text-start">{t('patients.gender')}</TableHead>
                  <TableHead className="text-start">{t('patients.age')}</TableHead>
                  <TableHead className="text-start">{t('patients.phone')}</TableHead>
                  <TableHead className="text-start">{t('clinics.title')}</TableHead>
                  <TableHead className="text-start">{t('cases.title')}</TableHead>
                  <TableHead className="text-start">{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filtered.map((p) => (
                  <TableRow key={p.id}>
                    <TableCell>
                      <div className="flex items-center gap-2">
                        <div className="w-8 h-8 rounded-full bg-primary/10 flex items-center justify-center">
                          <User className="w-4 h-4 text-primary" />
                        </div>
                        <span className="font-medium">{localizedText(i18n.language, p.name, p.nameAr)}</span>
                      </div>
                    </TableCell>
                    <TableCell>
                      <Badge variant="outline">{t(`patients.${p.gender}`)}</Badge>
                    </TableCell>
                    <TableCell>{p.age}</TableCell>
                    <TableCell>{p.phone}</TableCell>
                    <TableCell>{p.dentistName}</TableCell>
                    <TableCell>{p.casesCount}</TableCell>
                    <TableCell>
                      <div className="flex items-center gap-1">
                        <Button variant="ghost" size="sm" onClick={() => openEdit(p)}>
                          {t('common.edit')}
                        </Button>
                        <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setDeleteTarget(p)}>
                          {t('common.delete')}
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

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('patients.editPatient') : t('patients.newPatient')}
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
