import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import {
  Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter,
} from '@/components/ui/dialog';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Plus, ShieldCheck, CheckCircle2, Users as UsersIcon, Lock } from 'lucide-react';
import { useAsyncData } from '@/hooks/useAsyncData';
import { rolesService, permissionsService } from '@/api/services';
import type { PermissionGroupDto, RoleDto } from '@/api/types';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { getErrorMessage } from '@/api/client';

const BUILT_IN_ROLES = ['LabAdmin', 'SysAdmin', 'Technician', 'Receptionist', 'ClinicPortal', 'DentistPortal'];

function isBuiltInRole(name: string): boolean {
  return BUILT_IN_ROLES.some((role) => role.toLowerCase() === name.toLowerCase());
}

interface RoleDialogValues {
  name: string;
  isActive: boolean;
  permissions: string[];
}

function RoleDialog({
  open,
  onOpenChange,
  title,
  initialName,
  initialIsActive,
  initialPermissions,
  groups,
  submitting,
  error,
  onSubmit,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  initialName: string;
  initialIsActive: boolean;
  initialPermissions: string[];
  groups: PermissionGroupDto[];
  submitting: boolean;
  error: string | null;
  onSubmit: (values: RoleDialogValues) => void;
}) {
  const { t } = useTranslation();
  const [name, setName] = useState(initialName);
  const [isActive, setIsActive] = useState(initialIsActive);
  const [selected, setSelected] = useState<Set<string>>(new Set(initialPermissions));
  const [fullAccess, setFullAccess] = useState(initialPermissions.includes('*'));
  const [nameError, setNameError] = useState<string | null>(null);
  const wasOpen = useRef(false);

  useEffect(() => {
    if (open && !wasOpen.current) {
      setName(initialName);
      setIsActive(initialIsActive);
      setSelected(new Set(initialPermissions));
      setFullAccess(initialPermissions.includes('*'));
      setNameError(null);
    }
    wasOpen.current = open;
  }, [open, initialName, initialIsActive, initialPermissions]);

  const validateName = (value: string): string | null => {
    const trimmed = value.trim();
    if (!trimmed) return t('validation.required', { field: t('roles.name') });
    if (trimmed.length < 2) return t('validation.minLength', { field: t('roles.name'), min: 2 });
    if (trimmed.length > 100) return t('validation.maxLength', { field: t('roles.name'), max: 100 });
    return null;
  };

  const togglePermission = (key: string) => {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  };

  const toggleFullAccess = (checked: boolean) => {
    setFullAccess(checked);
    if (!checked) {
      // Dropping full access must also drop the wildcard, otherwise it is
      // re-submitted alongside the individual permissions and still wins.
      setSelected((prev) => {
        const next = new Set(prev);
        next.delete('*');
        return next;
      });
    }
  };

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const message = validateName(name);
    setNameError(message);
    if (message) {
      document.getElementById('roleName')?.focus();
      return;
    }
    onSubmit({
      name: name.trim(),
      isActive,
      permissions: fullAccess ? ['*'] : Array.from(selected).filter((p) => p !== '*'),
    });
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4">
          {error && (
            <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
              {error}
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label htmlFor="roleName">
                {t('roles.name')}
                <span className="text-destructive ml-1">*</span>
              </Label>
              <Input
                id="roleName"
                value={name}
                onChange={(e) => {
                  setName(e.target.value);
                  if (nameError) setNameError(validateName(e.target.value));
                }}
                onBlur={() => setNameError(validateName(name))}
                disabled={submitting}
                required
                aria-invalid={Boolean(nameError)}
                aria-describedby={nameError ? 'roleName-error' : undefined}
              />
              {nameError && (
                <p id="roleName-error" className="text-xs text-destructive">{nameError}</p>
              )}
            </div>
            <div className="space-y-2">
              <Label>{t('roles.status')}</Label>
              <label className="flex items-center gap-2 h-9 text-sm">
                <input
                  type="checkbox"
                  checked={isActive}
                  onChange={(e) => setIsActive(e.target.checked)}
                  disabled={submitting}
                  className="h-4 w-4 accent-primary"
                />
                {t('users.active')}
              </label>
            </div>
          </div>

          <div className="rounded-md border border-border p-3">
            <label className="flex items-start gap-2 text-sm">
              <input
                type="checkbox"
                checked={fullAccess}
                onChange={(e) => toggleFullAccess(e.target.checked)}
                disabled={submitting}
                className="h-4 w-4 mt-0.5 accent-primary"
              />
              <span>
                <span className="font-medium">{t('roles.fullAccess')}</span>
                <span className="block text-xs text-muted-foreground">{t('roles.fullAccessHint')}</span>
              </span>
            </label>
          </div>

          <div className={cn('space-y-4', fullAccess && 'opacity-50')}>
            {groups.map((group) => (
              <div key={group.module}>
                <h4 className="text-sm font-semibold mb-2">{t(`permissions.modules.${group.module}`)}</h4>
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
                  {group.permissions.map((permission) => (
                    <label key={permission.key} className="flex items-center gap-2 text-sm">
                      <input
                        type="checkbox"
                        checked={fullAccess || selected.has(permission.key)}
                        disabled={fullAccess || submitting}
                        onChange={() => togglePermission(permission.key)}
                        className="h-4 w-4 accent-primary"
                      />
                      {t(`permissions.actions.${permission.action}`)}
                    </label>
                  ))}
                </div>
              </div>
            ))}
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

export default function Roles() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  const { data, loading, error, reload } = useAsyncData<RoleDto[]>(() => rolesService.list(), []);
  const { data: groupsData, error: groupsError } = useAsyncData<PermissionGroupDto[]>(
    () => permissionsService.catalog(),
    [],
  );

  const roles = data ?? [];
  const groups = groupsData ?? [];

  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<RoleDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<RoleDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    if (!success) return;
    const id = setTimeout(() => setSuccess(null), 4000);
    return () => clearTimeout(id);
  }, [success]);

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (role: RoleDto) => { setEditing(role); setFormError(null); setDialogOpen(true); };

  const handleSubmit = async (values: RoleDialogValues) => {
    setSubmitting(true);
    setFormError(null);
    setSuccess(null);
    try {
      if (editing) {
        await rolesService.update(editing.roleID, values);
        setSuccess(t('roles.updated'));
      } else {
        await rolesService.create(values);
        setSuccess(t('roles.created'));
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
    setFormError(null);
    try {
      await rolesService.delete(deleteTarget.roleID);
      setDeleteTarget(null);
      setSuccess(t('roles.deleted'));
      await reload();
    } catch (err) {
      setFormError(getErrorMessage(err));
      setDeleteTarget(null);
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className={cn('flex items-center justify-between', isRTL && 'flex-row-reverse')}>
        <div>
          <h1 className="text-2xl font-bold">{t('roles.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('roles.subtitle')}</p>
        </div>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 mr-2" />
          {t('roles.newRole')}
        </Button>
      </div>

      {success && (
        <div className="flex items-center gap-2 rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700 dark:text-green-400">
          <CheckCircle2 className="w-4 h-4" />
          {success}
        </div>
      )}

      {groupsError && <ErrorState message={groupsError} />}
      {formError && !dialogOpen && (
        <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
          {formError}
        </div>
      )}

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && roles.length === 0 && <EmptyState />}

      {!loading && !error && roles.length > 0 && (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {roles.map((role) => {
            const builtIn = isBuiltInRole(role.name);
            const canDelete = !builtIn && role.userCount === 0;
            return (
              <Card key={role.roleID} className={cn('hover:shadow-md transition-shadow', !role.isActive && 'opacity-70')}>
                <CardContent className="p-5">
                  <div className={cn('flex items-start justify-between', isRTL && 'flex-row-reverse')}>
                    <div className={cn('flex items-center gap-3', isRTL && 'flex-row-reverse')}>
                      <div className="w-11 h-11 rounded-full bg-primary/10 flex items-center justify-center">
                        <ShieldCheck className="w-5 h-5 text-primary" />
                      </div>
                      <div className={isRTL ? 'text-right' : ''}>
                        <h3 className="font-semibold">{role.name}</h3>
                        <div className={cn('flex items-center gap-2 mt-1', isRTL && 'flex-row-reverse')}>
                          <Badge variant={role.isActive ? 'default' : 'secondary'}>
                            {role.isActive ? t('users.active') : t('users.inactive')}
                          </Badge>
                          {builtIn && <Badge variant="outline">{t('roles.builtIn')}</Badge>}
                        </div>
                      </div>
                    </div>
                  </div>

                  <div className={cn('flex items-center gap-4 mt-4 text-sm text-muted-foreground', isRTL && 'flex-row-reverse')}>
                    <span className="flex items-center gap-1">
                      <UsersIcon className="w-4 h-4" /> {role.userCount} {t('roles.users')}
                    </span>
                    <span className="flex items-center gap-1">
                      <Lock className="w-4 h-4" />
                      {role.permissions.includes('*')
                        ? t('roles.fullAccess')
                        : `${role.permissions.length} ${t('roles.permissions')}`}
                    </span>
                  </div>

                  <div className={cn('flex items-center gap-2 mt-4', isRTL && 'flex-row-reverse')}>
                    <Button variant="outline" size="sm" onClick={() => openEdit(role)}>
                      {t('common.edit')}
                    </Button>
                    <Button
                      variant="destructive"
                      size="sm"
                      disabled={!canDelete}
                      title={!canDelete ? (builtIn ? t('roles.builtInCannotDelete') : t('roles.inUse')) : undefined}
                      onClick={() => setDeleteTarget(role)}
                    >
                      {t('common.delete')}
                    </Button>
                  </div>
                </CardContent>
              </Card>
            );
          })}
        </div>
      )}

      <RoleDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('roles.editRole') : t('roles.newRole')}
        initialName={editing?.name ?? ''}
        initialIsActive={editing?.isActive ?? true}
        initialPermissions={editing?.permissions ?? []}
        groups={groups}
        submitting={submitting}
        error={formError}
        onSubmit={handleSubmit}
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
