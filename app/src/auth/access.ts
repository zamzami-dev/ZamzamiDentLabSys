import type { UserDto } from '@/api/types';

/** Roles that can manage users, roles and permissions. */
const ADMIN_ROLES = ['labadmin', 'sysadmin'];

export function isAdmin(user: UserDto | null | undefined): boolean {
  if (!user) return false;

  const roleName = (user.roleName ?? '').toLowerCase();
  if (roleName) return ADMIN_ROLES.includes(roleName);

  // Fallback for sessions stored before RoleName was returned by the API.
  return user.roleId === 1 || user.roleId === 6;
}

export function hasPermission(user: UserDto | null | undefined, permission: string): boolean {
  if (!user) return false;
  if (user.permissions?.includes('*')) return true;
  return user.permissions?.includes(permission) ?? false;
}
