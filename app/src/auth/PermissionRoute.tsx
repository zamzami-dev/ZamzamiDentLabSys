import { Outlet } from 'react-router';
import { useTranslation } from 'react-i18next';
import { ShieldAlert } from 'lucide-react';
import { useAuth } from './AuthContext';
import { hasPermission, isAdmin } from './access';

/**
 * Guards routes that require a specific permission claim. Admins always pass;
 * the sidebar hides the link for everyone else.
 */
export function PermissionRoute({ permission }: { permission: string }) {
  const { user } = useAuth();
  const { t } = useTranslation();

  if (!isAdmin(user) && !hasPermission(user, permission)) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[50vh] gap-3 text-center">
        <ShieldAlert className="w-12 h-12 text-muted-foreground" />
        <h2 className="text-xl font-semibold">{t('common.accessDenied')}</h2>
        <p className="text-sm text-muted-foreground max-w-md">{t('common.accessDeniedHint')}</p>
      </div>
    );
  }

  return <Outlet />;
}
