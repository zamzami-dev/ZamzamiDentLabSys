import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { useFormat } from '@/hooks/useFormat';
import { Plus, Search, CheckCircle2, ShieldAlert } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { useAsyncData } from '@/hooks/useAsyncData';
import { usersService, rolesService } from '@/api/services';
import type { RoleDto, UserListDto } from '@/api/types';
import { EntityFormDialog, type FieldDef } from '@/components/common/EntityFormDialog';
import { ConfirmDialog } from '@/components/common/ConfirmDialog';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';
import { getErrorMessage } from '@/api/client';

export default function Users() {
  const { t } = useTranslation();
  const { date } = useFormat();
  const { user: currentUser } = useAuth();

  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');

  useEffect(() => {
    const id = setTimeout(() => setDebouncedSearch(search), 300);
    return () => clearTimeout(id);
  }, [search]);

  const { data, loading, error, reload } = useAsyncData<UserListDto[]>(
    () => usersService.list(debouncedSearch || undefined),
    [debouncedSearch],
  );
  const { data: rolesData, error: rolesError } = useAsyncData<RoleDto[]>(
    () => rolesService.list(),
    [],
  );

  const users = data ?? [];
  const roles = rolesData ?? [];
  const roleOptions = roles.map((role) => ({ value: String(role.roleID), label: role.name }));
  const linkedTypeOptions = [
    { value: '', label: t('users.linkedEntityNone') },
    { value: 'Technician', label: t('nav.technicians') },
    { value: 'Dentist', label: t('nav.dentists') },
    { value: 'Clinic', label: t('nav.clinics') },
  ];

  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<UserListDto | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<UserListDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    if (!success) return;
    const id = setTimeout(() => setSuccess(null), 4000);
    return () => clearTimeout(id);
  }, [success]);

  const openCreate = () => { setEditing(null); setFormError(null); setDialogOpen(true); };
  const openEdit = (u: UserListDto) => { setEditing(u); setFormError(null); setDialogOpen(true); };

  const fields: FieldDef[] = editing
    ? [
        { name: 'fullName', label: t('users.fullName'), type: 'text', required: true, minLength: 2, maxLength: 150 },
        { name: 'email', label: t('users.email'), type: 'text', email: true },
        { name: 'roleId', label: t('users.role'), type: 'select', required: true, options: roleOptions },
        { name: 'linkedEntityType', label: t('users.linkedEntityType'), type: 'select', options: linkedTypeOptions },
        { name: 'linkedEntityID', label: t('users.linkedEntityID'), type: 'number', min: 0 },
        { name: 'monthlySalary', label: t('common.monthlySalary'), type: 'number', min: 0, step: '0.01' },
        { name: 'newPassword', label: t('users.newPassword'), type: 'password', placeholder: t('users.newPasswordHint'), minLength: 6, maxLength: 100 },
        { name: 'isActive', label: t('users.active'), type: 'checkbox' },
      ]
    : [
        { name: 'username', label: t('users.username'), type: 'text', required: true, minLength: 3, maxLength: 50 },
        { name: 'password', label: t('users.password'), type: 'password', required: true, minLength: 6, maxLength: 100 },
        { name: 'fullName', label: t('users.fullName'), type: 'text', required: true, minLength: 2, maxLength: 150 },
        { name: 'email', label: t('users.email'), type: 'text', email: true },
        { name: 'roleId', label: t('users.role'), type: 'select', required: true, options: roleOptions },
        { name: 'linkedEntityType', label: t('users.linkedEntityType'), type: 'select', options: linkedTypeOptions },
        { name: 'linkedEntityID', label: t('users.linkedEntityID'), type: 'number', min: 0 },
        { name: 'monthlySalary', label: t('common.monthlySalary'), type: 'number', min: 0, step: '0.01' },
        { name: 'isActive', label: t('users.active'), type: 'checkbox' },
      ];

  const initialValues = editing
    ? {
        fullName: editing.fullName,
        email: editing.email,
        roleId: String(editing.roleId),
        linkedEntityType: editing.linkedEntityType ?? '',
        linkedEntityID: editing.linkedEntityID ?? '',
        monthlySalary: editing.monthlySalary ?? 0,
        newPassword: '',
        isActive: editing.isActive,
      }
    : {
        username: '',
        password: '',
        fullName: '',
        email: '',
        roleId: '',
        linkedEntityType: '',
        linkedEntityID: '',
        monthlySalary: 0,
        isActive: true,
      };

  const handleSubmit = async (values: Record<string, unknown>) => {
    setSubmitting(true);
    setFormError(null);
    setSuccess(null);
    try {
      const roleId = Number(values.roleId);
      if (!roleId) throw new Error(t('users.roleRequired'));

      const fullName = String(values.fullName ?? '').trim();
      const email = values.email ? String(values.email).trim() : null;

      const linkedEntityType = values.linkedEntityType ? String(values.linkedEntityType) : null;
      const linkedRaw = values.linkedEntityID;
      const linkedEntityID =
        linkedRaw === '' || linkedRaw === null || linkedRaw === undefined || Number(linkedRaw) <= 0
          ? null
          : Number(linkedRaw);

      if (editing) {
        await usersService.update(editing.userID, {
          fullName,
          email,
          roleId,
          isActive: Boolean(values.isActive),
          newPassword: values.newPassword ? String(values.newPassword) : null,
          monthlySalary: Number(values.monthlySalary ?? 0),
          linkedEntityType,
          linkedEntityID,
        });
        setSuccess(t('users.updated'));
      } else {
        await usersService.create({
          username: String(values.username ?? '').trim(),
          password: String(values.password ?? ''),
          fullName,
          email,
          roleId,
          isActive: Boolean(values.isActive),
          monthlySalary: Number(values.monthlySalary ?? 0),
          linkedEntityType,
          linkedEntityID,
        });
        setSuccess(t('users.created'));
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
      await usersService.delete(deleteTarget.userID);
      setDeleteTarget(null);
      setSuccess(t('users.deleted'));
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
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">{t('users.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('users.subtitle')}</p>
        </div>
        <Button onClick={openCreate}>
          <Plus className="w-4 h-4 me-2" />
          {t('users.newUser')}
        </Button>
      </div>

      {success && (
        <div className="flex items-center gap-2 rounded-md border border-green-500/40 bg-green-500/10 px-3 py-2 text-sm text-green-700 dark:text-green-400">
          <CheckCircle2 className="w-4 h-4" />
          {success}
        </div>
      )}

      {rolesError && (
        <div className="flex items-center gap-2 rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive">
          <ShieldAlert className="w-4 h-4" />
          {rolesError}
        </div>
      )}

      {formError && !dialogOpen && (
        <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
          {formError}
        </div>
      )}

      <Card>
        <CardContent className="p-4">
          <div className="flex items-center gap-4">
            <div className="relative flex-1 max-w-sm">
              <Search className="pointer-events-none absolute start-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                placeholder={t('users.search')}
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
      {!loading && !error && users.length === 0 && <EmptyState message={t('users.empty')} />}

      {!loading && !error && users.length > 0 && (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('users.user')}</TableHead>
                  <TableHead>{t('users.email')}</TableHead>
                  <TableHead>{t('users.role')}</TableHead>
                  <TableHead>{t('users.status')}</TableHead>
                  <TableHead>{t('users.lastLogin')}</TableHead>
                  <TableHead className="text-end">{t('common.actions')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {users.map((u) => {
                  const isSelf = u.userID === currentUser?.userID;
                  return (
                    <TableRow key={u.userID}>
                      <TableCell>
                        <div className="flex flex-col">
                          <span className="font-medium">{u.fullName}</span>
                          <span className="text-xs text-muted-foreground">@{u.username}</span>
                        </div>
                      </TableCell>
                      <TableCell className="text-muted-foreground">{u.email || '—'}</TableCell>
                      <TableCell>
                        <Badge variant="outline">{u.roleName}</Badge>
                      </TableCell>
                      <TableCell>
                        <Badge variant={u.isActive ? 'default' : 'secondary'}>
                          {u.isActive ? t('users.active') : t('users.inactive')}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-muted-foreground">
                        {u.lastLogin ? date(u.lastLogin) : t('users.never')}
                      </TableCell>
                      <TableCell>
                        <div className="flex items-center justify-end gap-2">
                          <Button variant="outline" size="sm" onClick={() => openEdit(u)}>
                            {t('common.edit')}
                          </Button>
                          <Button
                            variant="destructive"
                            size="sm"
                            disabled={isSelf}
                            title={isSelf ? t('users.cannotDeleteSelf') : undefined}
                            onClick={() => setDeleteTarget(u)}
                          >
                            {t('common.delete')}
                          </Button>
                        </div>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <EntityFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        title={editing ? t('users.editUser') : t('users.newUser')}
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
        description={t('common.deleteConfirm', { name: deleteTarget?.fullName ?? '' })}
        loading={deleting}
        onConfirm={handleDelete}
      />
    </div>
  );
}
