import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, ArrowRight } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { workStagesService } from '@/api/services';
import { mapWorkStage } from '@/api/mappers';
import type { WorkStage } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function WorkStages() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const labId = user?.labID ?? 1;

  const { data, loading, error, reload } = useAsyncData<WorkStage[]>(
    async () => (await workStagesService.list(labId)).map((dto, index) => mapWorkStage(dto, index)),
    [labId],
  );

  const stages = data ?? [];
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<WorkStage | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<WorkStage | null>(null);
  const [deleting, setDeleting] = useState(false);

  const fields: FieldDef[] = [
    { name: 'stageName', label: t('workStages.stageName'), type: 'text', required: true, minLength: 2, maxLength: 100 },
    { name: 'defaultDuration', label: t('common.defaultDuration'), type: 'number', min: 0, max: 32767 },
    { name: 'sortOrder', label: t('workStages.order'), type: 'number', required: true, min: 1, max: 255 },
    { name: 'isQCStage', label: t('common.qcStage'), type: 'checkbox' },
  ];

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (s: WorkStage) => { setEditing(s); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        stageName: editing.name,
        defaultDuration: editing.defaultDuration,
        sortOrder: editing.order,
        isQCStage: editing.isQcStage,
      }
    : {
        stageName: '',
        defaultDuration: 60,
        sortOrder: stages.length + 1,
        isQCStage: false,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        stageName: String(values.stageName ?? ''),
        defaultDuration: Number(values.defaultDuration ?? 60),
        sortOrder: Number(values.sortOrder ?? 1),
        isQCStage: Boolean(values.isQCStage),
      };
      if (editing) {
        await workStagesService.update(editing.id, payload);
      } else {
        await workStagesService.create(payload);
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
      await workStagesService.delete(deleteTarget.id);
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
        <h1 className="text-2xl font-bold">{t('workStages.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('workStages.newStage')}
        </Button>
      </div>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && stages.length === 0 && <EmptyState />}

      {!loading && !error && stages.length > 0 && (
        <div className="relative">
          <div className={cn('absolute top-8 bottom-8 w-0.5 bg-border', isRTL ? 'right-8' : 'left-8')} />
          <div className="space-y-6">
            {stages.map((stage, index) => (
              <Card key={stage.id} className="relative hover:shadow-md transition-shadow">
                <CardContent className="p-5">
                  <div className={cn('flex items-center gap-6', isRTL && 'flex-row-reverse')}>
                    <div
                      className="w-16 h-16 rounded-full flex items-center justify-center flex-shrink-0 shadow-md"
                      style={{ backgroundColor: stage.color }}
                    >
                      <span className="text-white font-bold text-lg">{stage.order}</span>
                    </div>
                    <div className={cn('flex-1', isRTL ? 'text-right' : '')}>
                      <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                        <h3 className="text-lg font-semibold">{stage.name}</h3>
                        <Badge variant="outline">{t('workStages.stageName')}</Badge>
                      </div>
                      <p className="text-muted-foreground mt-1">{stage.description}</p>
                    </div>
                    {index < stages.length - 1 && (
                      <div className={cn('hidden md:flex', isRTL && 'rotate-180')}>
                        <ArrowRight className="w-6 h-6 text-muted-foreground" />
                      </div>
                    )}
                  </div>
                  <div className={cn('flex items-center gap-2 mt-3', isRTL && 'flex-row-reverse')}>
                    <Button variant="outline" size="sm" onClick={() => openEdit(stage)}>
                      {t('common.edit')}
                    </Button>
                    <Button variant="destructive" size="sm" onClick={() => setDeleteTarget(stage)}>
                      {t('common.delete')}
                    </Button>
                  </div>
                </CardContent>
              </Card>
            ))}
          </div>
        </div>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('workStages.editStage') : t('workStages.newStage')}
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
