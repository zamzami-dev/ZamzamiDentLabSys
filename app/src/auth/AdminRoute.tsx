import { Outlet } from 'react-router';
import { useTranslation } from 'react-i18next';
import { ShieldAlert } from 'lucide-react';
import { useAuth } from './AuthContext';
import { isAdmin } from './access';

/**
 * Guards the user/role/permission management routes. The sidebar hides these
 * links for non-admins, and this guard also blocks direct URL access.
 */
export function AdminRoute() {
  const { user } = useAuth();
  const { t } = useTranslation();

  if (!isAdmin(user)) {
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
