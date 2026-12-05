import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';
import { cn } from '@/lib/utils';
import { useLanguage } from '@/hooks/useLanguage';
import { useAuth } from '@/auth/AuthContext';
import { isAdmin } from '@/auth/access';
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
} from 'lucide-react';

interface AppSidebarProps {
  open: boolean;
  onToggle: () => void;
}

const navItems = [
  { path: '/', icon: LayoutDashboard, labelKey: 'nav.dashboard' },
  { path: '/cases', icon: Briefcase, labelKey: 'nav.cases' },
  { path: '/requests', icon: ClipboardList, labelKey: 'nav.requests' },
  { path: '/clinics', icon: Building2, labelKey: 'nav.clinics' },
  { path: '/dentists', icon: Stethoscope, labelKey: 'nav.dentists' },
  { path: '/patients', icon: Users, labelKey: 'nav.patients' },
  { path: '/products', icon: Package, labelKey: 'nav.products' },
  { path: '/materials', icon: TestTube, labelKey: 'nav.materials' },
  { path: '/suppliers', icon: Truck, labelKey: 'nav.suppliers' },
  { path: '/purchases', icon: ShoppingCart, labelKey: 'nav.purchases' },
  { path: '/custody', icon: HandCoins, labelKey: 'nav.custody' },
  { path: '/balances', icon: Scale, labelKey: 'nav.balances' },
  { path: '/inventory', icon: Warehouse, labelKey: 'nav.inventory' },
  { path: '/invoices', icon: FileText, labelKey: 'nav.invoices' },
  { path: '/payments', icon: CreditCard, labelKey: 'nav.payments' },
  { path: '/expenses', icon: Receipt, labelKey: 'nav.expenses' },
  { path: '/salaries', icon: Users, labelKey: 'nav.salaries' },
  { path: '/vouchers', icon: FileText, labelKey: 'nav.vouchers' },
  { path: '/cash', icon: Banknote, labelKey: 'nav.cash' },
  { path: '/technicians', icon: Wrench, labelKey: 'nav.technicians' },
  { path: '/work-stages', icon: GitBranch, labelKey: 'nav.workStages' },
  { path: '/users', icon: UserCog, labelKey: 'nav.users', adminOnly: true },
  { path: '/roles', icon: ShieldCheck, labelKey: 'nav.roles', adminOnly: true },
  { path: '/permissions', icon: KeyRound, labelKey: 'nav.permissions', adminOnly: true },
  { path: '/settings', icon: Settings, labelKey: 'nav.settings' },
];

export function AppSidebar({ open, onToggle }: AppSidebarProps) {
  const { t } = useTranslation();
  const { isRTL } = useLanguage();
  const { user } = useAuth();
  const location = useLocation();
  const visibleItems = navItems.filter((item) => !item.adminOnly || isAdmin(user));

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
      <nav className="flex-1 py-4 px-2 space-y-1 overflow-y-auto">
        {visibleItems.map((item) => {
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
