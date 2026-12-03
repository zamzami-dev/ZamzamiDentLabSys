import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import {
  Table, TableBody, TableCell, TableHead, TableHeader, TableRow,
} from '@/components/ui/table';
import { useLanguage } from '@/hooks/useLanguage';
import { cn } from '@/lib/utils';
import { Check, Minus, KeyRound, ShieldCheck, Users as UsersIcon } from 'lucide-react';
import { useAsyncData } from '@/hooks/useAsyncData';
import { permissionsService, rolesService } from '@/api/services';
import type { PermissionGroupDto, RoleDto } from '@/api/types';
import { LoadingState, ErrorState, EmptyState } from '@/components/common/AsyncState';

function roleHasPermission(role: RoleDto, key: string): boolean {
  return role.permissions.includes('*') || role.permissions.includes(key);
}

export default function Permissions() {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();

  const { data: groupsData, loading: groupsLoading, error: groupsError, reload: reloadGroups } =
    useAsyncData<PermissionGroupDto[]>(() => permissionsService.catalog(), []);
  const { data: rolesData, loading: rolesLoading, error: rolesError, reload: reloadRoles } =
    useAsyncData<RoleDto[]>(() => rolesService.list(), []);

  const groups = groupsData ?? [];
  const roles = rolesData ?? [];
  const loading = groupsLoading || rolesLoading;
  const error = groupsError ?? rolesError;
  const reload = async () => { await Promise.all([reloadGroups(), reloadRoles()]); };

  const totalPermissions = groups.reduce((sum, group) => sum + group.permissions.length, 0);
  const fullAccessRoles = roles.filter((role) => role.permissions.includes('*')).length;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">{t('permissions.title')}</h1>
        <p className="text-sm text-muted-foreground">{t('permissions.subtitle')}</p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <Card>
          <CardContent className="p-5 flex items-center gap-3">
            <div className="w-11 h-11 rounded-full bg-primary/10 flex items-center justify-center">
              <KeyRound className="w-5 h-5 text-primary" />
            </div>
            <div>
              <p className="text-2xl font-bold">{totalPermissions}</p>
              <p className="text-xs text-muted-foreground">{t('permissions.totalPermissions')}</p>
            </div>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5 flex items-center gap-3">
            <div className="w-11 h-11 rounded-full bg-primary/10 flex items-center justify-center">
              <ShieldCheck className="w-5 h-5 text-primary" />
            </div>
            <div>
              <p className="text-2xl font-bold">{roles.length}</p>
              <p className="text-xs text-muted-foreground">{t('permissions.totalRoles')}</p>
            </div>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5 flex items-center gap-3">
            <div className="w-11 h-11 rounded-full bg-primary/10 flex items-center justify-center">
              <UsersIcon className="w-5 h-5 text-primary" />
            </div>
            <div>
              <p className="text-2xl font-bold">{fullAccessRoles}</p>
              <p className="text-xs text-muted-foreground">{t('permissions.fullAccessRoles')}</p>
            </div>
          </CardContent>
        </Card>
      </div>

      <p className="text-sm text-muted-foreground">{t('permissions.readOnlyNote')}</p>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} onRetry={reload} />}
      {!loading && !error && (groups.length === 0 || roles.length === 0) && <EmptyState />}

      {!loading && !error && groups.length > 0 && roles.length > 0 && (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="min-w-[220px]">{t('permissions.permission')}</TableHead>
                  {roles.map((role) => (
                    <TableHead key={role.roleID} className="text-center whitespace-nowrap">
                      <div className={cn('flex flex-col items-center gap-1', isRTL && 'items-center')}>
                        <span>{role.name}</span>
                        <Badge variant="outline" className="text-[10px]">
                          {role.permissions.includes('*')
                            ? t('roles.fullAccess')
                            : `${role.permissions.length}`}
                        </Badge>
                      </div>
                    </TableHead>
                  ))}
                </TableRow>
              </TableHeader>
              <TableBody>
                {groups.flatMap((group) => [
                  <TableRow key={`group-${group.module}`} className="bg-muted/50 hover:bg-muted/50">
                    <TableCell colSpan={roles.length + 1} className="font-semibold">
                      {t(`permissions.modules.${group.module}`)}
                    </TableCell>
                  </TableRow>,
                  ...group.permissions.map((permission) => (
                    <TableRow key={permission.key}>
                      <TableCell>
                        <div className="flex flex-col">
                          <span>{t(`permissions.actions.${permission.action}`)}</span>
                          <span className="text-xs text-muted-foreground font-mono">{permission.key}</span>
                        </div>
                      </TableCell>
                      {roles.map((role) => (
                        <TableCell key={`${role.roleID}-${permission.key}`} className="text-center">
                          {roleHasPermission(role, permission.key) ? (
                            <Check className="w-4 h-4 text-green-600 inline" />
                          ) : (
                            <Minus className="w-4 h-4 text-muted-foreground/40 inline" />
                          )}
                        </TableCell>
                      ))}
                    </TableRow>
                  )),
                ])}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}
    </div>
  );
}
