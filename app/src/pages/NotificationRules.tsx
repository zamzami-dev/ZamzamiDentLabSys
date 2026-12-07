import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Switch } from '@/components/ui/switch';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from '@/components/ui/dialog';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, Bell, Pencil, Trash2, Send, Users, Shield, User, Globe } from 'lucide-react';
import { useAsyncData } from '@/hooks/useAsyncData';
import { notificationRulesService, notificationsService } from '@/api/services';
import type {
  NotificationRuleDto,
  NotificationRuleMetaDto,
  NotificationRulePayload,
  NotificationRuleTargetPayload,
} from '@/api/types';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { getErrorMessage } from '@/api/client';
import { toast } from 'sonner';

const NOTIFICATION_TYPES = [
  'CaseReady',
  'CaseDue',
  'StockLow',
  'ReworkRequest',
  'PaymentReceived',
  'InvoiceOverdue',
  'SystemAlert',
] as const;

const AUDIENCE_TYPES = [
  { value: 1, key: 'all', icon: Globe },
  { value: 2, key: 'role', icon: Shield },
  { value: 3, key: 'user', icon: User },
  { value: 4, key: 'permission', icon: Users },
] as const;

interface TargetRow {
  targetType: number;
  roleID?: number;
  userID?: number;
  permissionKey?: string;
}

interface RuleFormValues {
  type: number;
  name: string;
  isActive: boolean;
  inAppEnabled: boolean;
  emailEnabled: boolean;
  smsEnabled: boolean;
  whatsAppEnabled: boolean;
  isCritical: boolean;
  targets: TargetRow[];
}

function toTargetRows(rule: NotificationRuleDto | null): TargetRow[] {
  if (!rule || rule.targets.length === 0) {
    return [{ targetType: 4 }];
  }
  return rule.targets.map((target) => ({
    targetType:
      target.targetType === 'All' ? 1 :
      target.targetType === 'Role' ? 2 :
      target.targetType === 'User' ? 3 : 4,
    roleID: target.roleID ?? undefined,
    userID: target.userID ?? undefined,
    permissionKey: target.permissionKey ?? undefined,
  }));
}

function emptyTarget(): TargetRow {
  return { targetType: 4 };
}

function RuleDialog({
  open,
  onOpenChange,
  rule,
  meta,
  submitting,
  error,
  onSubmit,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  rule: NotificationRuleDto | null;
  meta: NotificationRuleMetaDto;
  submitting: boolean;
  error: string | null;
  onSubmit: (payload: NotificationRulePayload) => void;
}) {
  const { t } = useTranslation();
  const [values, setValues] = useState<RuleFormValues>(() => ({
    type: rule ? NOTIFICATION_TYPES.indexOf(rule.type as typeof NOTIFICATION_TYPES[number]) + 1 : 1,
    name: rule?.name ?? '',
    isActive: rule?.isActive ?? true,
    inAppEnabled: rule?.inAppEnabled ?? true,
    emailEnabled: rule?.emailEnabled ?? false,
    smsEnabled: rule?.smsEnabled ?? false,
    whatsAppEnabled: rule?.whatsAppEnabled ?? false,
    isCritical: rule?.isCritical ?? false,
    targets: toTargetRows(rule),
  }));
  const [formError, setFormError] = useState<string | null>(null);
  const wasOpen = useRef(false);

  useEffect(() => {
    if (open && !wasOpen.current) {
      setValues({
        type: rule ? NOTIFICATION_TYPES.indexOf(rule.type as typeof NOTIFICATION_TYPES[number]) + 1 : 1,
        name: rule?.name ?? '',
        isActive: rule?.isActive ?? true,
        inAppEnabled: rule?.inAppEnabled ?? true,
        emailEnabled: rule?.emailEnabled ?? false,
        smsEnabled: rule?.smsEnabled ?? false,
        whatsAppEnabled: rule?.whatsAppEnabled ?? false,
        isCritical: rule?.isCritical ?? false,
        targets: toTargetRows(rule),
      });
      setFormError(null);
    }
    wasOpen.current = open;
  }, [open, rule]);

  const updateTarget = (index: number, patch: Partial<TargetRow>) => {
    setValues((current) => ({
      ...current,
      targets: current.targets.map((target, i) =>
        i === index ? { ...target, ...patch } : target),
    }));
  };

  const changeTargetType = (index: number, targetType: number) => {
    updateTarget(index, {
      targetType,
      roleID: undefined,
      userID: undefined,
      permissionKey: undefined,
    });
  };

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (values.targets.length === 0) {
      setFormError(t('notificationRules.atLeastOneTarget'));
      return;
    }
    const incomplete = values.targets.some((target) =>
      (target.targetType === 2 && !target.roleID) ||
      (target.targetType === 3 && !target.userID) ||
      (target.targetType === 4 && !target.permissionKey));
    if (incomplete) {
      setFormError(t('notificationRules.incompleteTarget'));
      return;
    }

    setFormError(null);
    onSubmit({
      type: values.type,
      name: values.name.trim() || null,
      isActive: values.isActive,
      inAppEnabled: values.inAppEnabled,
      emailEnabled: values.emailEnabled,
      smsEnabled: values.smsEnabled,
      whatsAppEnabled: values.whatsAppEnabled,
      isCritical: values.isCritical,
      targets: values.targets.map<NotificationRuleTargetPayload>((target) => ({
        targetType: target.targetType,
        roleID: target.targetType === 2 ? target.roleID ?? null : null,
        userID: target.targetType === 3 ? target.userID ?? null : null,
        permissionKey: target.targetType === 4 ? target.permissionKey ?? null : null,
      })),
    });
  };

  const displayError = formError ?? error;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>
            {rule ? t('notificationRules.editRule') : t('notificationRules.newRule')}
          </DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-5">
          {displayError && (
            <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
              {displayError}
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label>{t('notificationRules.type')}</Label>
              <Select
                value={String(values.type)}
                onValueChange={(value) => setValues((current) => ({ ...current, type: Number(value) }))}
                disabled={submitting}
              >
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {NOTIFICATION_TYPES.map((type, index) => (
                    <SelectItem key={type} value={String(index + 1)}>
                      {t(`notificationRules.types.${type}`, { defaultValue: type })}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-2">
              <Label htmlFor="ruleName">{t('notificationRules.name')}</Label>
              <Input
                id="ruleName"
                value={values.name}
                placeholder={t('notificationRules.namePlaceholder')}
                onChange={(event) => setValues((current) => ({ ...current, name: event.target.value }))}
                disabled={submitting}
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="flex items-center justify-between rounded-md border border-border px-3 py-2">
              <span className="text-sm font-medium">{t('notificationRules.active')}</span>
              <Switch
                checked={values.isActive}
                onCheckedChange={(checked) => setValues((current) => ({ ...current, isActive: checked }))}
                disabled={submitting}
              />
            </div>
            <div className="flex items-center justify-between rounded-md border border-border px-3 py-2">
              <span className="text-sm font-medium">{t('notificationRules.critical')}</span>
              <Switch
                checked={values.isCritical}
                onCheckedChange={(checked) => setValues((current) => ({ ...current, isCritical: checked }))}
                disabled={submitting}
              />
            </div>
          </div>
          <p className="text-xs text-muted-foreground -mt-3">{t('notificationRules.criticalHint')}</p>

          <div className="space-y-2">
            <Label>{t('notificationRules.channels')}</Label>
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
              <label className="flex items-center gap-2 rounded-md border border-border px-3 py-2 text-sm">
                <Switch
                  checked={values.inAppEnabled}
                  onCheckedChange={(checked) => setValues((current) => ({ ...current, inAppEnabled: checked }))}
                  disabled={submitting}
                />
                {t('notificationRules.inApp')}
              </label>
              <label className="flex items-center gap-2 rounded-md border border-border px-3 py-2 text-sm opacity-60">
                <Switch checked={values.emailEnabled} disabled />
                {t('notificationRules.email')}
              </label>
              <label className="flex items-center gap-2 rounded-md border border-border px-3 py-2 text-sm opacity-60">
                <Switch checked={values.smsEnabled} disabled />
                {t('notificationRules.sms')}
              </label>
              <label className="flex items-center gap-2 rounded-md border border-border px-3 py-2 text-sm opacity-60">
                <Switch checked={values.whatsAppEnabled} disabled />
                {t('notificationRules.whatsApp')}
              </label>
            </div>
            <p className="text-xs text-muted-foreground">{t('notificationRules.channelsHint')}</p>
          </div>

          <div className="space-y-3">
            <div>
              <Label>{t('notificationRules.audience')}</Label>
              <p className="text-xs text-muted-foreground">{t('notificationRules.audienceHint')}</p>
            </div>

            <div className="space-y-2">
              {values.targets.map((target, index) => (
                <div key={index} className="grid grid-cols-1 sm:grid-cols-[160px_1fr_auto] gap-2 items-center rounded-md border border-border p-2">
                  <Select
                    value={String(target.targetType)}
                    onValueChange={(value) => changeTargetType(index, Number(value))}
                    disabled={submitting}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {AUDIENCE_TYPES.map((audience) => (
                        <SelectItem key={audience.value} value={String(audience.value)}>
                          {t(`notificationRules.audiences.${audience.key}`)}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>

                  {target.targetType === 1 && (
                    <span className="text-sm text-muted-foreground">{t('notificationRules.allUsers')}</span>
                  )}

                  {target.targetType === 2 && (
                    <Select
                      value={target.roleID ? String(target.roleID) : undefined}
                      onValueChange={(value) => updateTarget(index, { roleID: Number(value) })}
                      disabled={submitting}
                    >
                      <SelectTrigger>
                        <SelectValue placeholder={t('notificationRules.selectRole')} />
                      </SelectTrigger>
                      <SelectContent>
                        {meta.roles.map((role) => (
                          <SelectItem key={role.roleID} value={String(role.roleID)}>
                            {role.name}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  )}

                  {target.targetType === 3 && (
                    <Select
                      value={target.userID ? String(target.userID) : undefined}
                      onValueChange={(value) => updateTarget(index, { userID: Number(value) })}
                      disabled={submitting}
                    >
                      <SelectTrigger>
                        <SelectValue placeholder={t('notificationRules.selectUser')} />
                      </SelectTrigger>
                      <SelectContent>
                        {meta.users.map((user) => (
                          <SelectItem key={user.userID} value={String(user.userID)}>
                            {user.fullName}{user.roleName ? ` — ${user.roleName}` : ''}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  )}

                  {target.targetType === 4 && (
                    <Select
                      value={target.permissionKey}
                      onValueChange={(value) => updateTarget(index, { permissionKey: value })}
                      disabled={submitting}
                    >
                      <SelectTrigger>
                        <SelectValue placeholder={t('notificationRules.selectPermission')} />
                      </SelectTrigger>
                      <SelectContent>
                        {meta.permissions.map((permission) => (
                          <SelectItem key={permission} value={permission}>
                            {permission}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  )}

                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="text-destructive"
                    title={t('notificationRules.removeTarget')}
                    disabled={submitting || values.targets.length <= 1}
                    onClick={() => setValues((current) => ({
                      ...current,
                      targets: current.targets.filter((_, i) => i !== index),
                    }))}
                  >
                    <Trash2 className="w-4 h-4" />
                  </Button>
                </div>
              ))}
            </div>

            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={submitting}
              onClick={() => setValues((current) => ({
                ...current,
                targets: [...current.targets, emptyTarget()],
              }))}
            >
              <Plus className="w-4 h-4 mr-2" />
              {t('notificationRules.addTarget')}
            </Button>
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)} disabled={submitting}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" disabled={submitting}>
              {submitting ? t('common.saving') : t('common.save')}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

function audienceLabel(target: NotificationRuleDto['targets'][number], t: (key: string, options?: Record<string, unknown>) => string): string {
  if (target.displayName) return target.displayName;
  if (target.targetType === 'All') return t('notificationRules.allUsers');
  if (target.targetType === 'Permission') return target.permissionKey ?? t('notificationRules.permission');
  return t(`notificationRules.${target.targetType.toLowerCase()}`);
}

export default function NotificationRules() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  const { data, loading, error, reload } = useAsyncData<NotificationRuleDto[]>(
    () => notificationRulesService.list(),
    [],
  );
  const { data: metaData, loading: metaLoading, error: metaError, reload: reloadMeta } =
    useAsyncData<NotificationRuleMetaDto>(() => notificationRulesService.meta(), []);

  const rules = data ?? [];
  const meta = metaData ?? { roles: [], users: [], permissions: [] };

  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<NotificationRuleDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<NotificationRuleDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [testing, setTesting] = useState(false);

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (rule: NotificationRuleDto) => { setEditing(rule); setFormError(null); setDialogOpen(true); };

  const handleSubmit = async (payload: NotificationRulePayload) => {
    setSubmitting(true);
    setFormError(null);
    try {
      if (editing) {
        await notificationRulesService.update(editing.notificationRuleID, payload);
        toast.success(t('notificationRules.updated'));
      } else {
        await notificationRulesService.create(payload);
        toast.success(t('notificationRules.created'));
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
      await notificationRulesService.remove(deleteTarget.notificationRuleID);
      setDeleteTarget(null);
      toast.success(t('notificationRules.deleted'));
      await reload();
    } catch (err) {
      toast.error(getErrorMessage(err));
      setDeleteTarget(null);
    } finally {
      setDeleting(false);
    }
  };

  const handleTest = async () => {
    setTesting(true);
    try {
      await notificationsService.sendTest();
      toast.success(t('notificationRules.testSent'));
    } catch (err) {
      toast.error(getErrorMessage(err));
    } finally {
      setTesting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between gap-3 flex-wrap', isRTL && 'flex-row-reverse')}>
        <div>
          <h1 className="text-2xl font-bold">{t('notificationRules.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('notificationRules.subtitle')}</p>
        </div>
        <div className={cn('flex items-center gap-2', isRTL && 'flex-row-reverse')}>
          <Button variant="outline" onClick={handleTest} disabled={testing}>
            <Send className="w-4 h-4 mr-2" />
            {t('notificationRules.sendTest')}
          </Button>
          <Button onClick={openCreate} disabled={metaLoading || Boolean(metaError)}>
            <Plus className="w-4 h-4 mr-2" />
            {t('notificationRules.newRule')}
          </Button>
        </div>
      </div>

      {metaError && <ErrorState message={metaError} onRetry={reloadMeta} />}
      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && rules.length === 0 && (
        <EmptyState message={t('notificationRules.noRules')} />
      )}

      {!loading && !error && rules.length > 0 && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
          {rules.map((rule) => (
            <Card key={rule.notificationRuleID} className={cn(!rule.isActive && 'opacity-70')}>
              <CardContent className="p-5 space-y-4">
                <div className={cn('flex items-start justify-between gap-3', isRTL && 'flex-row-reverse')}>
                  <div className={cn('flex items-start gap-3', isRTL && 'flex-row-reverse')}>
                    <div className="w-10 h-10 rounded-full bg-primary/10 flex items-center justify-center flex-shrink-0">
                      <Bell className="w-5 h-5 text-primary" />
                    </div>
                    <div className={isRTL ? 'text-right' : ''}>
                      <h3 className="font-semibold">
                        {t(`notificationRules.types.${rule.type}`, { defaultValue: rule.type })}
                      </h3>
                      {rule.name && (
                        <p className="text-xs text-muted-foreground">{rule.name}</p>
                      )}
                      <div className={cn('flex items-center gap-2 mt-1 flex-wrap', isRTL && 'flex-row-reverse')}>
                        <Badge variant={rule.isActive ? 'default' : 'secondary'}>
                          {rule.isActive ? t('notificationRules.active') : t('common.inactive')}
                        </Badge>
                        {rule.isCritical && <Badge variant="destructive">{t('notificationRules.critical')}</Badge>}
                        {!rule.inAppEnabled && <Badge variant="secondary">{t('notificationRules.inApp')}: {t('common.no')}</Badge>}
                      </div>
                    </div>
                  </div>

                  <div className={cn('flex items-center gap-1', isRTL && 'flex-row-reverse')}>
                    <Button variant="ghost" size="icon" onClick={() => openEdit(rule)} title={t('common.edit')}>
                      <Pencil className="w-4 h-4" />
                    </Button>
                    <Button
                      variant="ghost"
                      size="icon"
                      className="text-destructive"
                      onClick={() => setDeleteTarget(rule)}
                      title={t('common.delete')}
                    >
                      <Trash2 className="w-4 h-4" />
                    </Button>
                  </div>
                </div>

                <div className="space-y-1">
                  <p className="text-xs font-medium text-muted-foreground">{t('notificationRules.audience')}</p>
                  <div className={cn('flex items-center gap-1 flex-wrap', isRTL && 'flex-row-reverse')}>
                    {rule.targets.length === 0 ? (
                      <span className="text-xs text-muted-foreground">{t('notificationRules.noTargets')}</span>
                    ) : rule.targets.map((target, index) => (
                      <Badge key={index} variant="secondary">
                        {audienceLabel(target, t)}
                      </Badge>
                    ))}
                  </div>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}

      <RuleDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        rule={editing}
        meta={meta}
        submitting={submitting}
        error={formError}
        onSubmit={handleSubmit}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        title={t('common.delete')}
        description={t('common.deleteConfirm', {
          name: deleteTarget?.name ||
            t(`notificationRules.types.${deleteTarget?.type ?? ''}`, { defaultValue: deleteTarget?.type ?? '' }),
        })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}
