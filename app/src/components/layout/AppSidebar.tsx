import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';
import { cn } from '@/lib/utils';
import { useAuth } from '@/auth/AuthContext';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import {
  appLogoIcon as FlaskConical,
  isNavItemActive,
  visibleNavGroups,
} from '@/config/navigation';

interface AppSidebarProps {
  open: boolean;
  onToggle: () => void;
}

export function AppSidebar({ open, onToggle }: AppSidebarProps) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const location = useLocation();
  const visibleGroups = visibleNavGroups(user);

  return (
    <>
      {/* Mobile backdrop */}
      {open && (
        <button
          type="button"
          aria-label={t('common.close')}
          className="fixed inset-0 z-30 bg-black/40 lg:hidden"
          onClick={onToggle}
        />
      )}

      <aside
        className={cn(
          'fixed top-0 start-0 z-40 flex h-full w-64 flex-col border-e border-border bg-card transition-transform duration-300 ease-in-out lg:transition-[width]',
          open ? 'translate-x-0 lg:w-64' : '-translate-x-full rtl:translate-x-full lg:w-16',
          'lg:translate-x-0',
        )}
      >
        {/* Logo */}
        <div
          className={cn(
            'flex h-16 items-center gap-3 border-b border-border px-4',
            !open && 'lg:justify-center lg:px-2',
          )}
        >
          <div className="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-lg bg-primary">
            <FlaskConical className="h-5 w-5 text-primary-foreground" />
          </div>
          {open && (
            <div className="overflow-hidden">
              <h1 className="truncate text-lg font-bold">{t('app.name')}</h1>
            </div>
          )}
        </div>

        {/* Desktop collapse toggle */}
        <button
          type="button"
          onClick={onToggle}
          aria-label={open ? t('common.close') : t('common.menu')}
          className={cn(
            'absolute top-20 z-50 hidden h-6 w-6 -end-3 items-center justify-center rounded-full bg-primary text-primary-foreground shadow-md transition-colors hover:bg-primary/90 lg:flex',
          )}
        >
          {open ? (
            <ChevronLeft className="h-3 w-3 rtl:rotate-180" />
          ) : (
            <ChevronRight className="h-3 w-3 rtl:rotate-180" />
          )}
        </button>

        {/* Navigation */}
        <nav className="flex-1 space-y-3 overflow-y-auto px-2 py-4">
          {visibleGroups.map((group) => (
            <div key={group.titleKey} className="space-y-1">
              {open && (
                <p className="px-3 pb-1 pt-1 text-[11px] font-semibold text-muted-foreground/70">
                  {t(group.titleKey)}
                </p>
              )}
              {group.items.map((item) => {
                const Icon = item.icon;
                const isActive = isNavItemActive(location.pathname, item.path);

                return (
                  <Link
                    key={item.path}
                    to={item.path}
                    aria-current={isActive ? 'page' : undefined}
                    aria-label={!open ? t(item.labelKey) : undefined}
                    onClick={() => {
                      if (window.innerWidth < 1024) onToggle();
                    }}
                    className={cn(
                      'flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors',
                      isActive
                        ? 'bg-primary text-primary-foreground'
                        : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
                      !open && 'lg:justify-center lg:px-2',
                    )}
                    title={!open ? t(item.labelKey) : undefined}
                  >
                    <Icon className="h-5 w-5 flex-shrink-0" />
                    {open && <span className="truncate">{t(item.labelKey)}</span>}
                  </Link>
                );
              })}
            </div>
          ))}
        </nav>

        {/* Footer */}
        {open && (
          <div className="border-t border-border p-4">
            <p className="text-center text-xs text-muted-foreground">
              {t('app.name')} · {t('nav.version')}
            </p>
          </div>
        )}
      </aside>
    </>
  );
}
