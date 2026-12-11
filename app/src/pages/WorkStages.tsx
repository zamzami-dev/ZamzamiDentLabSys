import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Plus, ArrowRight } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { workStagesService } from '@/api/services';
import { mapWorkStage, localizedText } from '@/api/mappers';
import type { WorkStage } from '@/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function WorkStages() {
  const { t, i18n } = useTranslation();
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
    { name: 'stageNameAr', label: t('workStages.stageNameAr'), type: 'text', maxLength: 100 },
    { name: 'defaultDuration', label: t('common.defaultDuration'), type: 'number', min: 0, max: 32767 },
    { name: 'sortOrder', label: t('workStages.order'), type: 'number', required: true, min: 1, max: 255 },
    { name: 'isQCStage', label: t('common.qcStage'), type: 'checkbox' },
    {
      name: 'phase',
      label: t('workStages.phase'),
      type: 'select',
      options: [
        { value: 'Any', label: t('workStages.phases.any') },
        { value: 'PreTrial', label: t('workStages.phases.preTrial') },
        { value: 'PostTrial', label: t('workStages.phases.postTrial') },
      ],
    },
  ];

  const PHASE_NUM: Record<string, number> = { Any: 0, PreTrial: 1, PostTrial: 2 };

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (s: WorkStage) => { setEditing(s); setFormError(null); setDialogOpen(true); };

  const initialValues = editing
    ? {
        stageName: editing.name,
        stageNameAr: editing.nameAr ?? '',
        defaultDuration: editing.defaultDuration,
        sortOrder: editing.order,
        isQCStage: editing.isQcStage,
        phase: editing.phase || 'Any',
      }
    : {
        stageName: '',
        stageNameAr: '',
        defaultDuration: 60,
        sortOrder: stages.length + 1,
        isQCStage: false,
        phase: 'Any',
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    try {
      const payload = {
        stageName: String(values.stageName ?? ''),
        stageNameAr: values.stageNameAr ? String(values.stageNameAr) : null,
        defaultDuration: Number(values.defaultDuration ?? 60),
        sortOrder: Number(values.sortOrder ?? 1),
        isQCStage: Boolean(values.isQCStage),
        phase: PHASE_NUM[String(values.phase ?? 'Any')] ?? 0,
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
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">{t('workStages.title')}</h1>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 me-2" />
          {t('workStages.newStage')}
        </Button>
      </div>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && stages.length === 0 && <EmptyState />}

      {!loading && !error && stages.length > 0 && (
        <div className="relative">
          <div className="absolute bottom-8 start-8 top-8 w-0.5 bg-border" />
          <div className="space-y-6">
            {stages.map((stage, index) => (
              <Card key={stage.id} className="relative hover:shadow-md transition-shadow">
                <CardContent className="p-5">
                  <div className="flex items-center gap-6">
                    <div
                      className="w-16 h-16 rounded-full flex items-center justify-center flex-shrink-0 shadow-md"
                      style={{ backgroundColor: stage.color }}
                    >
                      <span className="text-white font-bold text-lg">{stage.order}</span>
                    </div>
                    <div className="flex-1">
                      <div className="flex items-center gap-3">
                        <h3 className="text-lg font-semibold">{localizedText(i18n.language, stage.name, stage.nameAr)}</h3>
                        <Badge variant="outline">{t('workStages.stageName')}</Badge>
                        <Badge variant="secondary">
                          {t(`workStages.phases.${stage.phase === 'PreTrial' ? 'preTrial' : stage.phase === 'PostTrial' ? 'postTrial' : 'any'}`)}
                        </Badge>
                      </div>
                      <p className="text-muted-foreground mt-1">
                        {stage.isQcStage
                          ? t('workStages.qcDescription')
                          : stage.defaultDuration && stage.defaultDuration > 0
                            ? t('workStages.estimatedDuration', { count: stage.defaultDuration })
                            : ''}
                      </p>
                    </div>
                    {index < stages.length - 1 && (
                      <div className="hidden md:flex">
                        <ArrowRight className="h-6 w-6 text-muted-foreground rtl:rotate-180" />
                      </div>
                    )}
                  </div>
                  <div className="flex items-center gap-2 mt-3">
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
