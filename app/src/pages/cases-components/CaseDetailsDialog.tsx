import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useFormat } from '@/hooks/useFormat';
import { useAuth } from '@/auth/AuthContext';
import { hasPermission } from '@/auth/access';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { cn } from '@/lib/utils';
import { casesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { localizedText } from '@/api/mappers';
import { ArrowDown, ArrowUp, CheckCircle, Hand, Lock, Pencil, Plus, Save, Trash2 } from 'lucide-react';
import { ToothStatusChart } from '@/components/common/ToothPicker';
import { parseTeeth, type ToothState } from '@/lib/teeth';
import type { Case, CaseStep, Technician } from '@/types';
import type { WorkStageDto } from '@/api/types';

interface CaseDetailsDialogProps {
  caseData: Case | null;
  technicians: Technician[];
  /** Lab stage catalogue, used to add stages to an item. */
  workStages: WorkStageDto[];
  canUpdate: boolean;
  /** May reassign a stage to another technician. */
  canAssign: boolean;
  /** Header data/items/stages may be managed (cases.update and not delivered/cancelled). */
  canEdit?: boolean;
  onEdit?: () => void;
  onUpdated: () => void;
}

const STEP_STATUS_NUM: Record<string, number> = {
  pending: 1,
  in_progress: 2,
  completed: 3,
  skipped: 4,
};

function deriveCaseToothStates(caseData: Case): Record<number, ToothState> {
  const result: Record<number, ToothState> = {};

  const items: { id: number | null; toothNumbers: string }[] =
    caseData.items.length > 0
      ? caseData.items.map((item) => ({ id: item.id, toothNumbers: item.toothNumbers }))
      : [{ id: null, toothNumbers: caseData.teeth }];

  for (const item of items) {
    const teeth = parseTeeth(item.toothNumbers);
    if (teeth.length === 0) continue;

    let steps: CaseStep[];
    if (item.id === null) {
      steps = caseData.steps;
    } else {
      steps = caseData.steps.filter((step) => step.itemID === item.id);
      if (steps.length === 0 && items.length === 1) {
        steps = caseData.steps.filter((step) => step.itemID == null);
      }
    }

    let state: ToothState;
    if (caseData.status === 'cancelled') {
      state = 'excluded';
    } else if (steps.some((step) => step.isQcStage && step.qcPassed === false)) {
      state = 'rework';
    } else if (
      steps.length > 0 &&
      steps.every((step) => step.status === 'completed' || step.status === 'skipped')
    ) {
      state = 'completed';
    } else if (steps.some((step) => step.status === 'in_progress')) {
      state = 'inProgress';
    } else {
      state = 'selected';
    }

    for (const tooth of teeth) result[tooth] = state;
  }

  return result;
}

function StepRow({
  caseId,
  step,
  index,
  technicians,
  currentTechnicianId,
  canUpdate,
  canAssign,
  canApproveQc,
  canManage,
  canMoveUp,
  canMoveDown,
  onMoveUp,
  onMoveDown,
  onRemove,
  onUpdated,
}: {
  caseId: number;
  step: CaseStep;
  index: number;
  technicians: Technician[];
  currentTechnicianId: number | null;
  canUpdate: boolean;
  canAssign: boolean;
  canApproveQc: boolean;
  canManage: boolean;
  canMoveUp: boolean;
  canMoveDown: boolean;
  onMoveUp: () => void;
  onMoveDown: () => void;
  onRemove: () => void;
  onUpdated: () => void;
}) {
  const { t, i18n } = useTranslation();
  const { date } = useFormat();
  const isTechnician = currentTechnicianId != null;
  const isMine = isTechnician && step.technicianID === currentTechnicianId;
  const isUnassigned = step.technicianID == null;
  // A technician may only touch their own stage, or an unassigned one they can claim.
  const stepEditable = canUpdate && (!isTechnician || isMine || isUnassigned);
  const [status, setStatus] = useState<'pending' | 'in_progress' | 'completed' | 'skipped'>(
    step.status
  );
  const [technicianId, setTechnicianId] = useState(() => {
    // Prefer the id from the API; fall back to a name match for older payloads.
    const fromId = step.technicianID
      ? technicians.find((technician) => technician.id === step.technicianID)?.id
      : undefined;
    const resolved = fromId ?? technicians.find((technician) => technician.name === step.technician)?.id;
    return resolved ? String(resolved) : '';
  });
  const [qc, setQc] = useState(step.qcPassed === true ? 'pass' : step.qcPassed === false ? 'fail' : '');
  const [remarks, setRemarks] = useState(step.remarks ?? '');
  const [isRework, setIsRework] = useState(false);
  const [faultSide, setFaultSide] = useState('');
  const [reworkFactor, setReworkFactor] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const save = async () => {
    setSaving(true);
    setError(null);
    try {
      await casesService.updateStep(caseId, step.id, {
        status: STEP_STATUS_NUM[status] ?? 1,
        technicianID: technicianId ? Number(technicianId) : null,
        remarks: remarks.trim() || null,
        qcPassed: step.isQcStage ? (qc === '' ? null : qc === 'pass') : null,
        isRework,
        faultSide: isRework && faultSide ? Number(faultSide) : null,
        reworkFactor:
          isRework && reworkFactor !== '' && reworkFactor !== null
            ? Number(reworkFactor)
            : null,
      });
      onUpdated();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  const claim = async () => {
    setSaving(true);
    setError(null);
    try {
      await casesService.claimStep(caseId, step.id);
      onUpdated();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  const isRemovable = canManage && step.status === 'pending';

  return (
    <div
      className={cn(
        'rounded-lg border p-3 space-y-2',
        step.status === 'completed' && 'bg-green-50 dark:bg-green-900/20 border-green-200 dark:border-green-800',
        step.status === 'in_progress' && 'bg-amber-50 dark:bg-amber-900/20 border-amber-200 dark:border-amber-800',
        step.status === 'pending' && 'bg-gray-50 dark:bg-gray-800/50 border-gray-200 dark:border-gray-700',
        step.status === 'skipped' && 'bg-slate-50 dark:bg-slate-800/50 border-slate-200 dark:border-slate-700 opacity-75',
      )}
    >
      <div className="flex items-center gap-3">
        <div
          className={cn(
            'w-8 h-8 rounded-full flex items-center justify-center flex-shrink-0 text-sm font-medium',
            step.status === 'completed' && 'bg-green-500 text-white',
            step.status === 'in_progress' && 'bg-amber-500 text-white',
            step.status === 'pending' && 'bg-gray-300 dark:bg-gray-600 text-gray-600 dark:text-gray-400',
            step.status === 'skipped' && 'bg-slate-400 text-white',
          )}
        >
          {step.status === 'completed' ? <CheckCircle className="w-4 h-4" /> : index + 1}
        </div>
        <div className="flex-1 min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <p className={cn('font-medium text-sm', step.status === 'skipped' && 'line-through')}>
              {step.name}
            </p>
            {step.phase && step.phase !== 'Any' && (
              <Badge variant="outline">
                {t(`workStages.phases.${step.phase === 'PreTrial' ? 'preTrial' : 'postTrial'}`)}
              </Badge>
            )}
            {step.isQcStage && (
              <Badge
                variant={step.qcPassed === false ? 'destructive' : 'secondary'}
              >
                {step.qcPassed === true
                  ? t('cases.qcPass')
                  : step.qcPassed === false
                    ? t('cases.qcFail')
                    : t('common.qcStage')}
              </Badge>
            )}
            {step.attemptNumber && step.attemptNumber > 1 && (
              <Badge variant="secondary">#{step.attemptNumber}</Badge>
            )}
            {isTechnician && !isMine && !isUnassigned && (
              <Badge variant="outline" className="gap-1">
                <Lock className="w-3 h-3" />
                {t('myWork.locked')}
              </Badge>
            )}
          </div>
          <div className="mt-0.5 flex flex-wrap items-center gap-x-3 gap-y-0.5 text-xs text-muted-foreground">
            {(step.technician || isUnassigned) && (
              <span>{step.technician || t('myWork.unassigned')}</span>
            )}
            {step.dueAt && <span>{date(step.dueAt)}</span>}
          </div>
        </div>
        {step.startedAt && (
          <div className="text-xs text-muted-foreground">
            {step.completedAt ? `${date(step.startedAt)} → ${date(step.completedAt)}` : date(step.startedAt)}
          </div>
        )}
        {canManage && (
          <div className="flex items-center gap-1">
            <Button
              type="button"
              size="icon-sm"
              variant="ghost"
              disabled={!canMoveUp}
              onClick={onMoveUp}
              title={t('cases.moveStageUp')}
            >
              <ArrowUp className="w-3.5 h-3.5" />
            </Button>
            <Button
              type="button"
              size="icon-sm"
              variant="ghost"
              disabled={!canMoveDown}
              onClick={onMoveDown}
              title={t('cases.moveStageDown')}
            >
              <ArrowDown className="w-3.5 h-3.5" />
            </Button>
            <Button
              type="button"
              size="icon-sm"
              variant="ghost"
              disabled={!isRemovable}
              onClick={onRemove}
              title={t('cases.removeStage')}
            >
              <Trash2 className="w-3.5 h-3.5 text-destructive" />
            </Button>
          </div>
        )}
      </div>

      {isTechnician && isUnassigned && step.status === 'pending' && (
        <div className="flex flex-wrap items-center gap-2">
          <Button size="sm" variant="outline" onClick={() => void claim()} disabled={saving}>
            <Hand className="w-3.5 h-3.5 me-1" />
            {saving ? t('common.saving') : t('myWork.actions.claim')}
          </Button>
        </div>
      )}

      {stepEditable && (
        <>
          <div className={cn('grid grid-cols-1 gap-2', canAssign ? 'md:grid-cols-4' : 'md:grid-cols-3')}>
            <select
              className="h-8 rounded-md border border-input bg-background px-2 text-xs"
              value={status}
              onChange={(event) => setStatus(event.target.value as typeof status)}
            >
              <option value="pending">{t('cases.stepStatuses.pending')}</option>
              <option value="in_progress">{t('cases.stepStatuses.in_progress')}</option>
              <option value="completed">{t('cases.stepStatuses.completed')}</option>
              <option value="skipped">{t('cases.stepStatuses.skipped')}</option>
            </select>
            {canAssign && (
              <select
                className="h-8 rounded-md border border-input bg-background px-2 text-xs"
                value={technicianId}
                onChange={(event) => setTechnicianId(event.target.value)}
              >
                <option value="">{t('cases.technician')}</option>
                {technicians.map((technician) => (
                  <option key={technician.id} value={technician.id}>
                    {localizedText(i18n.language, technician.name, technician.nameAr)}
                  </option>
                ))}
              </select>
            )}
            {step.isQcStage && canApproveQc ? (
              <select
                className="h-8 rounded-md border border-input bg-background px-2 text-xs"
                value={qc}
                onChange={(event) => setQc(event.target.value)}
              >
                <option value="">{t('cases.qcResult')}</option>
                <option value="pass">{t('cases.qcPass')}</option>
                <option value="fail">{t('cases.qcFail')}</option>
              </select>
            ) : (
              <Input
                className="h-8 text-xs"
                value={remarks}
                onChange={(event) => setRemarks(event.target.value)}
                placeholder={t('cases.remarks')}
              />
            )}
            <Button size="sm" variant="outline" onClick={() => void save()} disabled={saving}>
              <Save className="w-3 h-3 me-1" />
              {saving ? t('common.saving') : t('common.save')}
            </Button>
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <label className="flex items-center gap-2 text-xs">
              <input
                type="checkbox"
                checked={isRework}
                onChange={(event) => setIsRework(event.target.checked)}
                className="h-4 w-4 accent-primary"
              />
              {t('cases.rework')}
            </label>
            {isRework && (
              <>
                <select
                  className="h-8 rounded-md border border-input bg-background px-2 text-xs"
                  value={faultSide}
                  onChange={(event) => setFaultSide(event.target.value)}
                >
                  <option value="">{t('cases.faultSide')}</option>
                  <option value="1">{t('cases.faultSides.lab')}</option>
                  <option value="2">{t('cases.faultSides.clinic')}</option>
                  <option value="3">{t('cases.faultSides.patient')}</option>
                  <option value="4">{t('cases.faultSides.unknown')}</option>
                </select>
                <Input
                  type="number"
                  className="h-8 w-28 text-xs"
                  min={0}
                  max={1}
                  step="0.01"
                  value={reworkFactor}
                  onChange={(event) => setReworkFactor(event.target.value)}
                  placeholder={t('cases.reworkFactor')}
                />
              </>
            )}
          </div>
        </>
      )}

      {step.isQcStage && stepEditable && canApproveQc && (
        <Input
          className="h-8 text-xs"
          value={remarks}
          onChange={(event) => setRemarks(event.target.value)}
          placeholder={t('cases.remarks')}
        />
      )}

      {error && <p className="text-xs text-destructive">{error}</p>}
    </div>
  );
}

function StageAdder({
  caseId,
  itemId,
  workStages,
  existingStageIds,
  onUpdated,
}: {
  caseId: number;
  itemId: number;
  workStages: WorkStageDto[];
  existingStageIds: number[];
  onUpdated: () => void;
}) {
  const { t, i18n } = useTranslation();
  const [stageTypeId, setStageTypeId] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const available = workStages.filter((stage) => !existingStageIds.includes(stage.stageTypeID));
  if (available.length === 0) return null;

  const add = async () => {
    if (!stageTypeId) return;
    setSaving(true);
    setError(null);
    try {
      await casesService.addStep(caseId, {
        itemID: itemId,
        stageTypeID: Number(stageTypeId),
      });
      setStageTypeId('');
      onUpdated();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="flex flex-wrap items-center gap-2">
      <select
        className="h-8 rounded-md border border-input bg-background px-2 text-xs"
        value={stageTypeId}
        onChange={(event) => setStageTypeId(event.target.value)}
      >
        <option value="">{t('cases.selectStage')}</option>
        {available.map((stage) => (
          <option key={stage.stageTypeID} value={stage.stageTypeID}>
            {localizedText(i18n.language, stage.stageName, stage.stageNameAr)}
          </option>
        ))}
      </select>
      <Button
        type="button"
        size="sm"
        variant="outline"
        disabled={!stageTypeId || saving}
        onClick={() => void add()}
      >
        <Plus className="w-3.5 h-3.5 me-1" />
        {t('cases.addStage')}
      </Button>
      {error && <span className="text-xs text-destructive">{error}</span>}
    </div>
  );
}

export function CaseDetailsDialog({
  caseData,
  technicians,
  workStages,
  canUpdate,
  canAssign,
  canEdit,
  onEdit,
  onUpdated,
}: CaseDetailsDialogProps) {
  const { t, i18n } = useTranslation();
  const { date } = useFormat();
  const { user } = useAuth();
  const canApproveQc = hasPermission(user, 'qc.approve');
  const currentTechnicianId =
    user?.linkedEntityType?.toLowerCase() === 'technician' ? user.linkedEntityID ?? null : null;
  const [actionError, setActionError] = useState<string | null>(null);

  if (!caseData) return null;

  // Group steps by case item, keeping the backend sort order inside each group.
  const stepGroups = caseData.steps.reduce<{ key: string; label: string; steps: CaseStep[] }[]>(
    (groups, step) => {
      const key = step.itemID ? `item-${step.itemID}` : 'general';
      let group = groups.find((g) => g.key === key);
      if (!group) {
        group = { key, label: step.productName ?? '', steps: [] };
        groups.push(group);
      }
      if (!group.label && step.productName) group.label = step.productName;
      group.steps.push(step);
      return groups;
    },
    []
  );

  stepGroups.forEach((group) => {
    group.steps.sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0) || a.id - b.id);
  });

  const toothStates = deriveCaseToothStates(caseData);
  const hasTeeth = Object.keys(toothStates).length > 0;

  const moveStep = async (steps: CaseStep[], index: number, direction: -1 | 1) => {
    const target = index + direction;
    if (target < 0 || target >= steps.length) return;

    const reordered = [...steps];
    [reordered[index], reordered[target]] = [reordered[target], reordered[index]];

    const itemId = steps.find((step) => step.itemID != null)?.itemID ?? null;
    try {
      setActionError(null);
      await casesService.reorderSteps(caseData.id, {
        itemID: itemId,
        stepIDs: reordered.map((step) => step.id),
      });
      onUpdated();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  const removeStep = async (step: CaseStep) => {
    if (!window.confirm(t('cases.confirmRemoveStage'))) return;
    try {
      setActionError(null);
      await casesService.deleteStep(caseData.id, step.id);
      onUpdated();
    } catch (err) {
      setActionError(getErrorMessage(err));
    }
  };

  return (
    <div className="space-y-6">
      {canEdit && onEdit && (
        <div className="flex justify-end">
          <Button size="sm" variant="outline" onClick={onEdit}>
            <Pencil className="w-3.5 h-3.5 me-1" />
            {t('common.edit')}
          </Button>
        </div>
      )}
      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.patient')}</label>
          <p className="font-medium">{localizedText(i18n.language, caseData.patientName, caseData.patientNameAr)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.dentist')}</label>
          <p className="font-medium">{localizedText(i18n.language, caseData.dentistName, caseData.dentistNameAr)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.clinic')}</label>
          <p className="font-medium">{localizedText(i18n.language, caseData.clinicName, caseData.clinicNameAr)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.product')}</label>
          <p className="font-medium">{localizedText(i18n.language, caseData.product, caseData.productNameAr)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.material')}</label>
          <p className="font-medium">{caseData.material || '—'}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.shade')}</label>
          <p className="font-medium">{caseData.shade}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.receivedDate')}</label>
          <p className="font-medium tabular-nums">{date(caseData.receivedDate)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.trialDate')}</label>
          <p className="font-medium tabular-nums">{caseData.trialDate ? date(caseData.trialDate) : '—'}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.dueDate')}</label>
          <p className="font-medium tabular-nums">{date(caseData.dueDate)}</p>
        </div>
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.deliveredDate')}</label>
          <p className="font-medium tabular-nums">{caseData.deliveredDate ? date(caseData.deliveredDate) : '—'}</p>
        </div>
      </div>

      {hasTeeth && <ToothStatusChart states={toothStates} />}

      {caseData.notes && (
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.notes')}</label>
          <p className="text-sm mt-1">{caseData.notes}</p>
        </div>
      )}

      {caseData.specialInstructions && (
        <div>
          <label className="text-sm text-muted-foreground">{t('cases.specialInstructions')}</label>
          <p className="text-sm mt-1">{caseData.specialInstructions}</p>
        </div>
      )}

      <div>
        <h3 className="font-medium mb-3">{t('cases.steps')}</h3>
        {actionError && <p className="text-xs text-destructive mb-2">{actionError}</p>}
        <div className="space-y-5">
          {stepGroups.map((group) => {
            // Older cases may have steps without an item id; a single-item case
            // still resolves to that item for add/reorder operations.
            const groupItemId =
              group.steps.find((step) => step.itemID != null)?.itemID ??
              (caseData.items.length === 1 ? caseData.items[0].id : null);
            const canManageGroup = Boolean(canEdit && groupItemId);
            const existingStageIds = group.steps.map((step) => step.stageTypeID).filter((id): id is number => id != null);

            return (
              <div key={group.key} className="space-y-3">
                {group.label && (
                  <h4 className="text-sm font-semibold text-muted-foreground border-b border-border pb-1">
                    {group.label}
                  </h4>
                )}
                {group.steps.map((step, index) => (
                  <StepRow
                    key={`${step.id}-${step.status}-${String(step.qcPassed)}`}
                    caseId={caseData.id}
                    step={step}
                    index={index}
                    technicians={technicians}
                    currentTechnicianId={currentTechnicianId}
                    canUpdate={canUpdate}
                    canAssign={canAssign}
                    canApproveQc={canApproveQc}
                    canManage={canManageGroup}
                    canMoveUp={canManageGroup && index > 0}
                    canMoveDown={canManageGroup && index < group.steps.length - 1}
                    onMoveUp={() => void moveStep(group.steps, index, -1)}
                    onMoveDown={() => void moveStep(group.steps, index, 1)}
                    onRemove={() => void removeStep(step)}
                    onUpdated={onUpdated}
                  />
                ))}
                {canManageGroup && groupItemId != null && (
                  <StageAdder
                    caseId={caseData.id}
                    itemId={groupItemId}
                    workStages={workStages}
                    existingStageIds={existingStageIds}
                    onUpdated={onUpdated}
                  />
                )}
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}
