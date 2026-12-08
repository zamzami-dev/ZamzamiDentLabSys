import type { LucideIcon } from 'lucide-react';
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
  ScrollText,
  History,
  Wallet,
  BarChart3,
} from 'lucide-react';
import { hasPermission, isAdmin } from '@/auth/access';
import type { UserDto } from '@/api/types';

export interface NavItem {
  path: string;
  icon: LucideIcon;
  labelKey: string;
  permission?: string;
  adminOnly?: boolean;
}

export interface NavGroup {
  titleKey: string;
  items: NavItem[];
}

/**
 * Single source of truth for the sidebar and the global command palette, so a
 * route can never be visible in one place and missing from the other.
 */
export const navGroups: NavGroup[] = [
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
      { path: '/vouchers', icon: ScrollText, labelKey: 'nav.vouchers', permission: 'vouchers.view' },
      { path: '/expenses', icon: Receipt, labelKey: 'nav.expenses', permission: 'expenses.view' },
      { path: '/salaries', icon: Wallet, labelKey: 'nav.salaries', permission: 'salaries.view' },
      { path: '/custody', icon: HandCoins, labelKey: 'nav.custody', permission: 'custody.view' },
      { path: '/balances', icon: Scale, labelKey: 'nav.balances', permission: 'balances.view' },
      { path: '/reports', icon: BarChart3, labelKey: 'nav.reports', permission: 'reports.view' },
    ],
  },
  {
    titleKey: 'nav.groups.administration',
    items: [
      { path: '/technicians', icon: Wrench, labelKey: 'nav.technicians', permission: 'technicians.view' },
      { path: '/work-stages', icon: GitBranch, labelKey: 'nav.workStages', permission: 'workStages.view' },
      { path: '/pricing', icon: Calculator, labelKey: 'nav.pricing', permission: 'pricing.view' },
      { path: '/notification-rules', icon: BellRing, labelKey: 'nav.notificationRules', permission: 'notifications.manage' },
      { path: '/audit-logs', icon: History, labelKey: 'nav.auditLogs', permission: 'auditLogs.view' },
      { path: '/users', icon: UserCog, labelKey: 'nav.users', permission: 'users.view', adminOnly: true },
      { path: '/roles', icon: ShieldCheck, labelKey: 'nav.roles', permission: 'roles.view', adminOnly: true },
      { path: '/permissions', icon: KeyRound, labelKey: 'nav.permissions', permission: 'roles.view', adminOnly: true },
      { path: '/settings', icon: Settings, labelKey: 'nav.settings', permission: 'settings.view' },
    ],
  },
];

export const appLogoIcon = FlaskConical;

export function visibleNavGroups(user: UserDto | null | undefined): NavGroup[] {
  return navGroups
    .map((group) => ({
      ...group,
      items: group.items.filter((item) => {
        if (item.adminOnly && !isAdmin(user)) return false;
        if (item.permission && !isAdmin(user) && !hasPermission(user, item.permission)) return false;
        return true;
      }),
    }))
    .filter((group) => group.items.length > 0);
}

export function isNavItemActive(pathname: string, path: string): boolean {
  if (path === '/') return pathname === '/';
  return pathname === path || pathname.startsWith(`${path}/`);
}
