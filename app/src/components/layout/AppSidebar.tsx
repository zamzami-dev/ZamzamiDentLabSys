import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';
import { cn } from '@/lib/utils';
import { useLanguage } from '@/hooks/useLanguage';
import { useAuth } from '@/auth/AuthContext';
import { hasPermission, isAdmin } from '@/auth/access';
import {
  LayoutDashboard,
  Briefcase,
  ClipboardList,
  Building2,
  Stethoscope,
  Users,
  Package,
  TestTube,
  Truck,
  Warehouse,
  FileText,
  CreditCard,
  Wrench,
  GitBranch,
  Settings,
  ChevronLeft,
  ChevronRight,
  FlaskConical,
  UserCog,
  ShieldCheck,
  KeyRound,
  Banknote,
  Receipt,
  ShoppingCart,
  HandCoins,
  Scale,
  Calculator,
  BellRing,
} from 'lucide-react';

interface AppSidebarProps {
  open: boolean;
  onToggle: () => void;
}

interface NavItem {
  path: string;
  icon: typeof LayoutDashboard;
  labelKey: string;
  permission?: string;
  adminOnly?: boolean;
}

interface NavGroup {
  titleKey: string;
  items: NavItem[];
}

const navGroups: NavGroup[] = [
  {
    titleKey: 'nav.groups.operations',
    items: [
      { path: '/', icon: LayoutDashboard, labelKey: 'nav.dashboard', permission: 'dashboard.view' },
      { path: '/cases', icon: Briefcase, labelKey: 'nav.cases', permission: 'cases.view' },
      { path: '/requests', icon: ClipboardList, labelKey: 'nav.requests', permission: 'requests.view' },
      { path: '/clinics', icon: Building2, labelKey: 'nav.clinics', permission: 'clinics.view' },
      { path: '/dentists', icon: Stethoscope, labelKey: 'nav.dentists', permission: 'dentists.view' },
      { path: '/patients', icon: Users, labelKey: 'nav.patients', permission: 'patients.view' },
    ],
  },
  {
    titleKey: 'nav.groups.inventory',
    items: [
      { path: '/products', icon: Package, labelKey: 'nav.products', permission: 'products.view' },
      { path: '/materials', icon: TestTube, labelKey: 'nav.materials', permission: 'materials.view' },
      { path: '/inventory', icon: Warehouse, labelKey: 'nav.inventory', permission: 'inventory.view' },
      { path: '/suppliers', icon: Truck, labelKey: 'nav.suppliers', permission: 'suppliers.view' },
      { path: '/purchases', icon: ShoppingCart, labelKey: 'nav.purchases', permission: 'purchases.view' },
    ],
  },
  {
    titleKey: 'nav.groups.finance',
    items: [
      { path: '/invoices', icon: FileText, labelKey: 'nav.invoices', permission: 'invoices.view' },
      { path: '/payments', icon: CreditCard, labelKey: 'nav.payments', permission: 'payments.view' },
      { path: '/cash', icon: Banknote, labelKey: 'nav.cash', permission: 'cash.view' },
      { path: '/vouchers', icon: FileText, labelKey: 'nav.vouchers', permission: 'vouchers.view' },
      { path: '/expenses', icon: Receipt, labelKey: 'nav.expenses', permission: 'expenses.view' },
      { path: '/salaries', icon: Users, labelKey: 'nav.salaries', permission: 'salaries.view' },
      { path: '/custody', icon: HandCoins, labelKey: 'nav.custody', permission: 'custody.view' },
      { path: '/balances', icon: Scale, labelKey: 'nav.balances', permission: 'balances.view' },
    ],
  },
  {
    titleKey: 'nav.groups.administration',
    items: [
      { path: '/technicians', icon: Wrench, labelKey: 'nav.technicians', permission: 'technicians.view' },
      { path: '/work-stages', icon: GitBranch, labelKey: 'nav.workStages', permission: 'workStages.view' },
      { path: '/pricing', icon: Calculator, labelKey: 'nav.pricing', permission: 'pricing.view' },
      { path: '/notification-rules', icon: BellRing, labelKey: 'nav.notificationRules', permission: 'notifications.manage' },
      { path: '/users', icon: UserCog, labelKey: 'nav.users', permission: 'users.view', adminOnly: true },
      { path: '/roles', icon: ShieldCheck, labelKey: 'nav.roles', permission: 'roles.view', adminOnly: true },
      { path: '/permissions', icon: KeyRound, labelKey: 'nav.permissions', permission: 'roles.view', adminOnly: true },
      { path: '/settings', icon: Settings, labelKey: 'nav.settings', permission: 'settings.view' },
    ],
  },
];

export function AppSidebar({ open, onToggle }: AppSidebarProps) {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const location = useLocation();

  const visibleGroups = navGroups
    .map((group) => ({
      ...group,
      items: group.items.filter((item) => {
        if (item.adminOnly && !isAdmin(user)) return false;
        if (item.permission && !isAdmin(user) && !hasPermission(user, item.permission)) return false;
        return true;
      }),
    }))
    .filter((group) => group.items.length > 0);

  return (
    <aside
      className={cn(
        'fixed top-0 h-full bg-card border-border z-40 transition-all duration-300 ease-in-out flex flex-col',
        open ? 'w-64' : 'w-16',
        isRTL ? 'right-0 border-l' : 'left-0 border-r'
      )}
    >
      {/* Logo */}
      <div className={cn(
        'h-16 flex items-center gap-3 px-4 border-b border-border',
        !open && 'justify-center px-2'
      )}>
        <div className="w-8 h-8 rounded-lg bg-primary flex items-center justify-center flex-shrink-0">
          <FlaskConical className="w-5 h-5 text-primary-foreground" />
        </div>
        {open && (
          <div className="overflow-hidden">
            <h1 className="font-bold text-lg truncate">{t('app.name')}</h1>
          </div>
        )}
      </div>

      {/* Toggle Button */}
      <button
        onClick={onToggle}
        className={cn(
          'absolute -top-0 z-50 w-6 h-6 bg-primary text-primary-foreground rounded-full flex items-center justify-center shadow-md hover:bg-primary/90 transition-colors',
          open ? (isRTL ? '-left-3' : '-right-3') : (isRTL ? '-left-3' : '-right-3'),
          'top-20'
        )}
      >
        {isRTL ? (
          open ? <ChevronRight className="w-3 h-3" /> : <ChevronLeft className="w-3 h-3" />
        ) : (
          open ? <ChevronLeft className="w-3 h-3" /> : <ChevronRight className="w-3 h-3" />
        )}
      </button>

      {/* Navigation */}
      <nav className="flex-1 py-4 px-2 space-y-3 overflow-y-auto">
        {visibleGroups.map((group) => (
          <div key={group.titleKey} className="space-y-1">
            {open && (
              <p className="px-3 pt-1 pb-1 text-[11px] font-semibold uppercase tracking-wide text-muted-foreground/70">
                {t(group.titleKey)}
              </p>
            )}
            {group.items.map((item) => {
              const Icon = item.icon;
              const isActive = location.pathname === item.path;

              return (
                <Link
                  key={item.path}
                  to={item.path}
                  className={cn(
                    'flex items-center gap-3 px-3 py-2.5 rounded-lg transition-colors text-sm font-medium',
                    isActive
                      ? 'bg-primary text-primary-foreground'
                      : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
                    !open && 'justify-center px-2'
                  )}
                  title={!open ? t(item.labelKey) : undefined}
                >
                  <Icon className="w-5 h-5 flex-shrink-0" />
                  {open && <span className="truncate">{t(item.labelKey)}</span>}
                </Link>
              );
            })}
          </div>
        ))}
      </nav>

      {/* Footer */}
      {open && (
        <div className="p-4 border-t border-border">
          <p className="text-xs text-muted-foreground text-center">
            DentalLab Pro v1.0
          </p>
        </div>
      )}
    </aside>
  );
}
