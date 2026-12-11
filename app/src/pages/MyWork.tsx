import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAsyncData } from '@/hooks/useAsyncData';
import { useFormat } from '@/hooks/useFormat';
import { casesService } from '@/api/services';
import { getErrorMessage } from '@/api/client';
import { localizedText } from '@/api/mappers';
import type { MyWorkItemDto } from '@/api/types';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { CheckCircle2, Clock, Hand, Pause, Play, TimerOff } from 'lucide-react';
import { cn } from '@/lib/utils';

type WorkTab = 'all' | 'assigned' | 'inprogress' | 'overdue' | 'available' | 'completed';

const TABS: { value: WorkTab; labelKey: string; request?: string }[] = [
  { value: 'all', labelKey: 'myWork.tabs.all' },
  { value: 'assigned', labelKey: 'myWork.tabs.assigned', request: 'assigned' },
  { value: 'inprogress', labelKey: 'myWork.tabs.inProgress', request: 'inprogress' },
  { value: 'overdue', labelKey: 'myWork.tabs.overdue', request: 'overdue' },
  { value: 'available', labelKey: 'myWork.tabs.available', request: 'available' },
  { value: 'completed', labelKey: 'myWork.tabs.completed', request: 'completed' },
];

const STATUS_NUM = { pending: 1, in_progress: 2, completed: 3, skipped: 4 } as const;

function apiStatusToUi(status: string): keyof typeof STATUS_NUM {
  switch (status) {
    case 'InProgress':
      return 'in_progress';
    case 'Done':
      return 'completed';
    case 'Skipped':
      return 'skipped';
    default:
      return 'pending';
  }
}

function priorityKey(priority: string): string {
  return priority.toLowerCase();
}

export default function MyWork() {
  const { t, i18n } = useTranslation();
  const { date } = useFormat();
  const [tab, setTab] = useState<WorkTab>('all');
  const [busyStepId, setBusyStepId] = useState<number | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const requestTab = TABS.find((entry) => entry.value === tab)?.request;
  const { data, loading, error, reload } = useAsyncData<MyWorkItemDto[]>(
    () => casesService.myWork(requestTab),
    [requestTab]
  );

  const items = data ?? [];

  const runAction = async (step: MyWorkItemDto, action: () => Promise<unknown>) => {
    setBusyStepId(step.stepID);
    setActionError(null);
    try {
      await action();
      await reload();
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setBusyStepId(null);
    }
  };

  const claim = (step: MyWorkItemDto) =>
    runAction(step, () => casesService.claimStep(step.caseID, step.stepID));

  const setStatus = (step: MyWorkItemDto, status: keyof typeof STATUS_NUM) =>
    runAction(step, () =>
      casesService.updateStep(step.caseID, step.stepID, {
        status: STATUS_NUM[status],
        remarks: step.remarks ?? null,
      })
    );

  const renderActions = (step: MyWorkItemDto) => {
    const uiStatus = apiStatusToUi(step.status);
    const busy = busyStepId === step.stepID;

    if (uiStatus === 'pending' && !step.isAssignedToMe && step.canStart) {
      return (
        <Button size="sm" variant="default" disabled={busy} onClick={() => void claim(step)}>
          <Hand className="w-3.5 h-3.5 me-1" />
          {t('myWork.actions.claim')}
        </Button>
      );
    }

    if (uiStatus === 'pending' && step.isAssignedToMe) {
      return (
        <Button size="sm" disabled={busy || !step.canStart} onClick={() => void setStatus(step, 'in_progress')}>
          <Play className="w-3.5 h-3.5 me-1" />
          {t('myWork.actions.start')}
        </Button>
      );
    }

    if (uiStatus === 'in_progress') {
      return (
        <div className="flex items-center gap-2">
          <Button
            size="sm"
            variant="outline"
            disabled={busy}
            onClick={() => void setStatus(step, 'pending')}
          >
            <Pause className="w-3.5 h-3.5 me-1" />
            {t('myWork.actions.pause')}
          </Button>
          <Button size="sm" disabled={busy} onClick={() => void setStatus(step, 'completed')}>
            <CheckCircle2 className="w-3.5 h-3.5 me-1" />
            {t('myWork.actions.finish')}
          </Button>
        </div>
      );
    }

    return null;
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold">{t('myWork.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('myWork.subtitle')}</p>
        </div>
        <Button variant="outline" size="sm" onClick={() => void reload()} disabled={loading}>
          {t('common.reload')}
        </Button>
      </div>

      <Tabs value={tab} onValueChange={(value) => setTab(value as WorkTab)}>
        <TabsList className="flex-wrap h-auto">
          {TABS.map((entry) => (
            <TabsTrigger key={entry.value} value={entry.value}>
              {t(entry.labelKey)}
            </TabsTrigger>
          ))}
        </TabsList>
      </Tabs>

      {actionError && <p className="text-sm text-destructive">{actionError}</p>}

      {loading && !data ? (
        <LoadingState />
      ) : error ? (
        <ErrorState message={error} onRetry={() => void reload()} />
      ) : items.length === 0 ? (
        <EmptyState message={t('myWork.empty')} />
      ) : (
        <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
          {items.map((step) => {
            const uiStatus = apiStatusToUi(step.status);
            return (
              <Card
                key={step.stepID}
                className={cn(
                  'border-s-4',
                  step.isOverdue
                    ? 'border-s-destructive'
                    : uiStatus === 'in_progress'
                      ? 'border-s-amber-500'
                      : 'border-s-primary/40'
                )}
              >
                <CardContent className="p-4 space-y-3">
                  <div className="flex items-start justify-between gap-2">
                    <div className="min-w-0">
                      <p className="font-semibold truncate">{step.caseNumber}</p>
                      <p className="text-sm text-muted-foreground truncate">
                        {localizedText(i18n.language, step.patientName, step.patientNameAr) || '—'}
                      </p>
                    </div>
                    <div className="flex flex-col items-end gap-1">
                      <Badge variant="outline">{t(`cases.priorities.${priorityKey(step.priority)}`)}</Badge>
                      {step.isOverdue && (
                        <Badge variant="destructive">
                          <TimerOff className="w-3 h-3" />
                          {t('myWork.overdue')}
                        </Badge>
                      )}
                    </div>
                  </div>

                  <div className="text-sm space-y-1">
                    <p className="font-medium">{localizedText(i18n.language, step.stageName, step.stageNameAr)}</p>
                    <p className="text-muted-foreground">
                      {localizedText(i18n.language, step.productName, step.productNameAr) || '—'}
                      {step.toothNumbers ? ` · ${step.toothNumbers}` : ''}
                      {step.shadeCode ? ` · ${step.shadeCode}` : ''}
                    </p>
                  </div>

                  <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                    <Badge variant="secondary">
                      {t(`cases.stepStatuses.${uiStatus}`)}
                    </Badge>
                    <span className="inline-flex items-center gap-1">
                      <Clock className="w-3 h-3" />
                      {date(step.dueAt ?? step.dueDate)}
                    </span>
                    {step.technicianName && (
                      <span>{localizedText(i18n.language, step.technicianName, step.technicianNameAr)}</span>
                    )}
                    {step.attemptNumber > 1 && (
                      <span>{t('myWork.attempt', { number: step.attemptNumber })}</span>
                    )}
                  </div>

                  {!step.previousStageDone && step.previousStageName && (
                    <p className="text-xs text-destructive">
                      {t('myWork.waitingFor', {
                        stage: localizedText(i18n.language, step.previousStageName, step.previousStageNameAr),
                      })}
                    </p>
                  )}

                  {step.specialInstructions && (
                    <p className="text-xs rounded-md bg-muted p-2 line-clamp-3">{step.specialInstructions}</p>
                  )}

                  <div className="flex justify-end">{renderActions(step)}</div>
                </CardContent>
              </Card>
            );
          })}
        </div>
      )}
    </div>
  );
}
