import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Progress } from '@/components/ui/progress';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Search, Wrench, Phone, Mail, Briefcase } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { techniciansService } from '@/api/services';
import { mapTechnician } from '@/api/mappers';
import type { Technician } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Technicians() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<Technician[]>(
    async () => (await techniciansService.list(labId)).map(mapTechnician),
    [labId],
  );

  const technicians = data ?? [];
  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Technician | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Technician | null>(null);
  const [deleting, setDeleting] = useState(false);

  const filtered = technicians.filter(
    (tech) =>
      search === '' ||
      tech.name.toLowerCase().includes(search.toLowerCase()) ||
      tech.specialty.toLowerCase().includes(search.toLowerCase()),
  );

  const fields: FieldDef[] = [
    { name: 'firstName', label: t('common.firstName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'lastName', label: t('common.lastName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'specialization', label: t('technicians.specialty'), type: 'text', maxLength: 100 },
    { name: 'hourlyRate', label: t('common.hourlyRate'), type: 'number', min: 0 },
    { name: 'monthlySalary', label: t('common.monthlySalary'), type: 'number', min: 0, step: '0.01' },
    { name: 'phone', label: t('technicians.phone'), type: 'text', phone: true },
    { name: 'email', label: t('technicians.email'), type: 'text', email: true },
    { name: 'hiredAt', label: t('common.hiredAt'), type: 'date', dateNotFuture: true },
    { name: 'isActive', label: t('technicians.status'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (tech: Technician) => { setEditing(tech); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        firstName: editing.name.split(' ')[0] ?? '',
        lastName: editing.name.split(' ').slice(1).join(' '),
        specialization: editing.specialty,
        hourlyRate: editing.hourlyRate,
        monthlySalary: editing.monthlySalary,
        phone: editing.phone,
        email: editing.email,
        hiredAt: editing.hiredAt,
        isActive: editing.status === 'active',
      }
    : {
        firstName: '',
        lastName: '',
        specialization: '',
        hourlyRate: 0,
        monthlySalary: 0,
        phone: '',
        email: '',
        hiredAt: '',
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        firstName: String(values.firstName ?? ''),
        lastName: String(values.lastName ?? ''),
        specialization: values.specialization ? String(values.specialization) : null,
        hourlyRate: Number(values.hourlyRate ?? 0),
        monthlySalary: Number(values.monthlySalary ?? 0),
        phone: values.phone ? String(values.phone) : null,
        email: values.email ? String(values.email) : null,
        hiredAt: values.hiredAt ? String(values.hiredAt) : null,
        isActive: Boolean(values.isActive),
      };
      if (editing) {
        await techniciansService.update(editing.id, payload);
      } else {
        await techniciansService.create(payload);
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
      await techniciansService.delete(deleteTarget.id);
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
        <h1 className="text-2xl font-bold">{t('technicians.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('technicians.newTechnician')}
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
          {filtered.map((tech) => (
            <Card key={tech.id} className={cn('hover:shadow-md transition-shadow', tech.status === 'inactive' && 'opacity-60')}>
              <CardContent className="p-5">
                <div className={cn('flex items-start justify-between', isRTL && 'flex-row-reverse')}>
                  <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                    <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
                      <Wrench className="w-6 h-6 text-primary" />
                    </div>
                    <div className={isRTL ? 'text-right' : ''}>
                      <h3 className="font-semibold">{tech.name}</h3>
                      <Badge variant="outline" className="text-xs">{tech.specialty}</Badge>
                    </div>
                  </div>
                  <Badge variant={tech.status === 'active' ? 'default' : 'secondary'}>
                    {t(`technicians.${tech.status}`)}
                  </Badge>
                </div>
                <div className="mt-4 space-y-2">
                  <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <Phone className="w-4 h-4" />
                    <span>{tech.phone}</span>
                  </div>
                  <div className={cn('flex items-center gap-2 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <Mail className="w-4 h-4" />
                    <span>{tech.email}</span>
                  </div>
                </div>
                {tech.status === 'active' && (
                  <div className="mt-4 pt-3 border-t border-border">
                    <div className={cn('flex items-center justify-between mb-2', isRTL && 'flex-row-reverse')}>
                      <span className="text-sm text-muted-foreground flex items-center gap-1">
                        <Briefcase className="w-3 h-3" /> {t('cases.title')}
                      </span>
                      <span className="font-semibold">{tech.activeCases}</span>
                    </div>
                    <Progress value={Math.min(100, tech.activeCases * 5)} className="h-2" />
                  </div>
                )}
                <div className={cn('flex items-center gap-2 mt-3', isRTL && 'flex-row-reverse')}>
                  <Button variant="outline" size="sm" onClick={() => openEdit(tech)}>
                    {t('common.edit')}
                  </Button>
                  <Button variant="destructive" size="sm" onClick={() => setDeleteTarget(tech)}>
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
        title={editing ? t('technicians.editTechnician') : t('technicians.newTechnician')}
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
