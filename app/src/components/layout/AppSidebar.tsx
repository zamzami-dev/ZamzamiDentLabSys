import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';
import { cn } from '@/lib/utils';
import { useAuth } from '@/auth/AuthContext';
import { ChevronDown, ChevronLeft, ChevronRight } from 'lucide-react';
import {
  activeNavGroupKeys,
  appLogoIcon as FlaskConical,
  flattenNavGroups,
  isNavItemActive,
  visibleNavGroups,
  type NavGroup,
  type NavItem,
} from '@/config/navigation';

interface AppSidebarProps {
  open: boolean;
  onToggle: () => void;
}

const STORAGE_KEY = 'nav.collapsedGroups';

function loadCollapsed(): Set<string> {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return new Set();
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? new Set(parsed.filter((key) => typeof key === 'string')) : new Set();
  } catch {
    return new Set();
  }
}

function persistCollapsed(collapsed: Set<string>) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify([...collapsed]));
  } catch {
    /* storage unavailable — collapse state simply resets next load */
  }
}

interface GroupNodeProps {
  group: NavGroup;
  depth: number;
  pathname: string;
  activeKeys: Set<string>;
  collapsed: Set<string>;
  onToggleGroup: (key: string) => void;
  onNavigate: () => void;
}

function SidebarLink({
  item,
  pathname,
  onNavigate,
}: {
  item: NavItem;
  pathname: string;
  onNavigate: () => void;
}) {
  const { t } = useTranslation();
  const Icon = item.icon;
  const isActive = isNavItemActive(pathname, item.path);

  return (
    <Link
      to={item.path}
      aria-current={isActive ? 'page' : undefined}
      onClick={onNavigate}
      title={t(item.labelKey)}
      className={cn(
        'group/link relative flex items-center gap-2.5 rounded-lg px-2.5 py-2 text-[13px] font-medium transition-all duration-150',
        'before:absolute before:-start-[9px] before:top-1/2 before:h-px before:w-2 before:-translate-y-1/2 before:bg-border/70 before:transition-colors',
        isActive
          ? 'bg-gradient-to-r from-primary to-primary/90 text-primary-foreground shadow-sm shadow-primary/25 before:bg-primary'
          : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
      )}
    >
      <Icon
        className={cn(
          'h-[18px] w-[18px] flex-shrink-0 transition-transform duration-150',
          !isActive && 'group-hover/link:scale-105',
        )}
      />
      <span className="truncate">{t(item.labelKey)}</span>
    </Link>
  );
}

function GroupNode({
  group,
  depth,
  pathname,
  activeKeys,
  collapsed,
  onToggleGroup,
  onNavigate,
}: GroupNodeProps) {
  const { t } = useTranslation();
  const isTop = depth === 0;
  const isOpen = !collapsed.has(group.key);
  const isActive = activeKeys.has(group.key);
  const Icon = group.icon;
  const items = group.items ?? [];
  const children = group.children ?? [];

  return (
    <div className={cn(!isTop && 'relative')}>
      <button
        type="button"
        aria-expanded={isOpen}
        onClick={() => onToggleGroup(group.key)}
        className={cn(
          'group/branch flex w-full items-center gap-2 rounded-lg text-start transition-colors',
          isTop
            ? 'px-2.5 py-2 text-[13px] font-semibold'
            : 'relative px-2.5 py-1.5 text-xs font-medium',
          !isTop &&
            'before:absolute before:-start-[9px] before:top-1/2 before:h-px before:w-2 before:-translate-y-1/2 before:bg-border/70',
          isActive
            ? 'text-primary'
            : 'text-muted-foreground hover:bg-accent/60 hover:text-foreground',
        )}
      >
        {Icon ? (
          <Icon className={cn('flex-shrink-0', isTop ? 'h-[18px] w-[18px]' : 'h-3.5 w-3.5')} />
        ) : (
          <span
            className={cn(
              'flex-shrink-0 rounded-full bg-current',
              isTop ? 'h-1.5 w-1.5' : 'h-1 w-1',
              isActive ? 'opacity-90' : 'opacity-50',
            )}
          />
        )}
        <span className="flex-1 truncate">{t(group.titleKey)}</span>
        <ChevronDown
          className={cn(
            'h-3.5 w-3.5 flex-shrink-0 transition-transform duration-200',
            isOpen ? 'rotate-0' : '-rotate-90 rtl:rotate-90',
          )}
        />
      </button>

      {isOpen && (
        <div
          className={cn(
            'relative mt-0.5 space-y-0.5 border-s border-border/60',
            isTop ? 'ms-3 ps-2' : 'ms-4 ps-2',
          )}
        >
          {items.map((item) => (
            <SidebarLink
              key={item.path}
              item={item}
              pathname={pathname}
              onNavigate={onNavigate}
            />
          ))}
          {children.map((child) => (
            <GroupNode
              key={child.key}
              group={child}
              depth={depth + 1}
              pathname={pathname}
              activeKeys={activeKeys}
              collapsed={collapsed}
              onToggleGroup={onToggleGroup}
              onNavigate={onNavigate}
            />
          ))}
        </div>
      )}
    </div>
  );
}

export function AppSidebar({ open, onToggle }: AppSidebarProps) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const location = useLocation();
  const visibleGroups = useMemo(() => visibleNavGroups(user), [user]);
  const [collapsed, setCollapsed] = useState<Set<string>>(loadCollapsed);

  const activeKeys = useMemo(
    () => new Set(activeNavGroupKeys(visibleGroups, location.pathname)),
    [visibleGroups, location.pathname],
  );

  // Reveal the branch that owns the current route when navigation changes.
  useEffect(() => {
    if (activeKeys.size === 0) return;
    setCollapsed((prev) => {
      if (![...activeKeys].some((key) => prev.has(key))) return prev;
      const next = new Set(prev);
      for (const key of activeKeys) next.delete(key);
      persistCollapsed(next);
      return next;
    });
  }, [activeKeys]);

  const toggleGroup = (key: string) => {
    setCollapsed((prev) => {
      const next = new Set(prev);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      persistCollapsed(next);
      return next;
    });
  };

  const closeOnMobile = () => {
    if (window.innerWidth < 1024) onToggle();
  };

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
          <div className="flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary to-primary/80 shadow-sm shadow-primary/30">
            <FlaskConical className="h-5 w-5 text-primary-foreground" />
          </div>
          {open && (
            <div className="overflow-hidden">
              <h1 className="truncate text-lg font-bold leading-tight">{t('app.name')}</h1>
              <p className="truncate text-[10px] font-medium tracking-wide text-muted-foreground">
                {t('nav.version')}
              </p>
            </div>
          )}
        </div>

        {/* Desktop collapse toggle */}
        <button
          type="button"
          onClick={onToggle}
          aria-label={open ? t('common.close') : t('common.menu')}
          className="absolute top-20 z-50 hidden h-6 w-6 -end-3 items-center justify-center rounded-full border border-border bg-card text-foreground shadow-md transition-colors hover:bg-accent lg:flex"
        >
          {open ? (
            <ChevronLeft className="h-3 w-3 rtl:rotate-180" />
          ) : (
            <ChevronRight className="h-3 w-3 rtl:rotate-180" />
          )}
        </button>

        {/* Navigation */}
        {open ? (
          <nav className="flex-1 space-y-1 overflow-y-auto px-2 py-4">
            {visibleGroups.map((group) => (
              <GroupNode
                key={group.key}
                group={group}
                depth={0}
                pathname={location.pathname}
                activeKeys={activeKeys}
                collapsed={collapsed}
                onToggleGroup={toggleGroup}
                onNavigate={closeOnMobile}
              />
            ))}
          </nav>
        ) : (
          <nav className="flex-1 space-y-1 overflow-y-auto px-2 py-4">
            {flattenNavGroups(visibleGroups).map(({ item }) => {
              const Icon = item.icon;
              const isActive = isNavItemActive(location.pathname, item.path);
              const label = t(item.labelKey);
              return (
                <Link
                  key={item.path}
                  to={item.path}
                  aria-current={isActive ? 'page' : undefined}
                  aria-label={label}
                  title={label}
                  onClick={closeOnMobile}
                  className={cn(
                    'flex items-center justify-center rounded-lg px-2 py-2.5 transition-colors',
                    isActive
                      ? 'bg-primary text-primary-foreground shadow-sm shadow-primary/25'
                      : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
                  )}
                >
                  <Icon className="h-5 w-5 flex-shrink-0" />
                </Link>
              );
            })}
          </nav>
        )}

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
