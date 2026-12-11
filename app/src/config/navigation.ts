import type { LucideIcon } from 'lucide-react';
import {
  LayoutDashboard,
  LayoutGrid,
  Boxes,
  Landmark,
  Settings2,
  Briefcase,
  ClipboardList,
  ListChecks,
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
  permission?: string | string[];
  adminOnly?: boolean;
}

/**
 * A collapsible branch of the navigation tree. A group may hold leaf items,
 * child groups, or both — which lets the sidebar render a real hierarchy while
 * the command palette flattens it back into a searchable list.
 */
export interface NavGroup {
  /** Stable identifier used for collapse state and React keys. */
  key: string;
  titleKey: string;
  icon?: LucideIcon;
  items?: NavItem[];
  children?: NavGroup[];
}

/**
 * Single source of truth for the sidebar and the global command palette, so a
 * route can never be visible in one place and missing from the other.
 */
export const navGroups: NavGroup[] = [
  {
    key: 'operations',
    titleKey: 'nav.groups.operations',
    icon: LayoutGrid,
    items: [
      { path: '/', icon: LayoutDashboard, labelKey: 'nav.dashboard', permission: 'dashboard.view' },
    ],
    children: [
      {
        key: 'intake',
        titleKey: 'nav.groups.intake',
        items: [
          { path: '/requests', icon: ClipboardList, labelKey: 'nav.requests', permission: 'requests.view' },
          { path: '/clinics', icon: Building2, labelKey: 'nav.clinics', permission: 'clinics.view' },
          { path: '/dentists', icon: Stethoscope, labelKey: 'nav.dentists', permission: 'dentists.view' },
          { path: '/patients', icon: Users, labelKey: 'nav.patients', permission: 'patients.view' },
        ],
      },
      {
        key: 'production',
        titleKey: 'nav.groups.production',
        items: [
          { path: '/cases', icon: Briefcase, labelKey: 'nav.cases', permission: 'cases.view' },
          { path: '/my-work', icon: ListChecks, labelKey: 'nav.myWork', permission: 'cases.steps' },
        ],
      },
    ],
  },
  {
    key: 'inventory',
    titleKey: 'nav.groups.inventory',
    icon: Boxes,
    children: [
      {
        key: 'catalogue',
        titleKey: 'nav.groups.catalogue',
        items: [
          { path: '/products', icon: Package, labelKey: 'nav.products', permission: 'products.view' },
          { path: '/materials', icon: TestTube, labelKey: 'nav.materials', permission: 'materials.view' },
        ],
      },
      {
        key: 'supply',
        titleKey: 'nav.groups.supply',
        items: [
          { path: '/suppliers', icon: Truck, labelKey: 'nav.suppliers', permission: 'suppliers.view' },
          { path: '/purchases', icon: ShoppingCart, labelKey: 'nav.purchases', permission: 'purchases.view' },
          { path: '/inventory', icon: Warehouse, labelKey: 'nav.inventory', permission: 'inventory.view' },
        ],
      },
    ],
  },
  {
    key: 'finance',
    titleKey: 'nav.groups.finance',
    icon: Landmark,
    children: [
      {
        key: 'billing',
        titleKey: 'nav.groups.billing',
        items: [
          { path: '/invoices', icon: FileText, labelKey: 'nav.invoices', permission: 'invoices.view' },
          { path: '/payments', icon: CreditCard, labelKey: 'nav.payments', permission: 'payments.view' },
        ],
      },
      {
        key: 'treasury',
        titleKey: 'nav.groups.treasury',
        items: [
          { path: '/cash', icon: Banknote, labelKey: 'nav.cash', permission: 'cash.view' },
          { path: '/vouchers', icon: ScrollText, labelKey: 'nav.vouchers', permission: 'vouchers.view' },
          { path: '/expenses', icon: Receipt, labelKey: 'nav.expenses', permission: 'expenses.view' },
          { path: '/salaries', icon: Wallet, labelKey: 'nav.salaries', permission: 'salaries.view' },
          { path: '/custody', icon: HandCoins, labelKey: 'nav.custody', permission: 'custody.view' },
          { path: '/balances', icon: Scale, labelKey: 'nav.balances', permission: 'balances.view' },
        ],
      },
      {
        key: 'analytics',
        titleKey: 'nav.groups.analytics',
        items: [
          { path: '/reports', icon: BarChart3, labelKey: 'nav.reports', permission: ['reports.view', 'reports.operations'] },
        ],
      },
    ],
  },
  {
    key: 'administration',
    titleKey: 'nav.groups.administration',
    icon: Settings2,
    children: [
      {
        key: 'craft',
        titleKey: 'nav.groups.craft',
        items: [
          { path: '/technicians', icon: Wrench, labelKey: 'nav.technicians', permission: 'technicians.view' },
          { path: '/work-stages', icon: GitBranch, labelKey: 'nav.workStages', permission: 'workStages.view' },
          { path: '/pricing', icon: Calculator, labelKey: 'nav.pricing', permission: 'pricing.view' },
        ],
      },
      {
        key: 'access',
        titleKey: 'nav.groups.access',
        items: [
          { path: '/users', icon: UserCog, labelKey: 'nav.users', permission: 'users.view', adminOnly: true },
          { path: '/roles', icon: ShieldCheck, labelKey: 'nav.roles', permission: 'roles.view', adminOnly: true },
          { path: '/permissions', icon: KeyRound, labelKey: 'nav.permissions', permission: 'roles.view', adminOnly: true },
        ],
      },
      {
        key: 'system',
        titleKey: 'nav.groups.system',
        items: [
          { path: '/notification-rules', icon: BellRing, labelKey: 'nav.notificationRules', permission: 'notifications.manage' },
          { path: '/audit-logs', icon: History, labelKey: 'nav.auditLogs', permission: 'audit.view' },
          { path: '/settings', icon: Settings, labelKey: 'nav.settings', permission: 'settings.view' },
        ],
      },
    ],
  },
];

export const appLogoIcon = FlaskConical;

function canSeeItem(item: NavItem, user: UserDto | null | undefined): boolean {
  if (item.adminOnly && !isAdmin(user)) return false;
  if (item.permission) {
    if (isAdmin(user)) return true;
    const required = Array.isArray(item.permission) ? item.permission : [item.permission];
    if (!required.some((permission) => hasPermission(user, permission))) return false;
  }
  return true;
}

function filterGroup(group: NavGroup, user: UserDto | null | undefined): NavGroup | null {
  const items = (group.items ?? []).filter((item) => canSeeItem(item, user));
  const children = (group.children ?? [])
    .map((child) => filterGroup(child, user))
    .filter((child): child is NavGroup => child !== null);

  if (items.length === 0 && children.length === 0) return null;

  return { ...group, items, children };
}

/** Returns the tree with every empty branch and unpermitted page removed. */
export function visibleNavGroups(user: UserDto | null | undefined): NavGroup[] {
  return navGroups
    .map((group) => filterGroup(group, user))
    .filter((group): group is NavGroup => group !== null);
}

export function isNavItemActive(pathname: string, path: string): boolean {
  if (path === '/') return pathname === '/';
  return pathname === path || pathname.startsWith(`${path}/`);
}

/** Keys of every branch that contains the active route, deepest last. */
export function activeNavGroupKeys(groups: NavGroup[], pathname: string): string[] {
  const keys: string[] = [];

  const visit = (group: NavGroup): boolean => {
    const hasActiveItem = (group.items ?? []).some((item) =>
      isNavItemActive(pathname, item.path),
    );
    let hasActiveChild = false;
    for (const child of group.children ?? []) {
      if (visit(child)) hasActiveChild = true;
    }
    if (hasActiveItem || hasActiveChild) {
      keys.push(group.key);
      return true;
    }
    return false;
  };

  for (const group of groups) visit(group);
  return keys;
}

export interface FlatNavItem {
  item: NavItem;
  groupKey: string;
  groupTitleKey: string;
}

/** Flattens the tree into an ordered list of leaf pages for search palettes. */
export function flattenNavGroups(groups: NavGroup[]): FlatNavItem[] {
  const flat: FlatNavItem[] = [];

  const walk = (group: NavGroup) => {
    for (const item of group.items ?? []) {
      flat.push({ item, groupKey: group.key, groupTitleKey: group.titleKey });
    }
    for (const child of group.children ?? []) walk(child);
  };

  for (const group of groups) walk(group);
  return flat;
}
