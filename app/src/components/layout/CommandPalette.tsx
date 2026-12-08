import { useNavigate } from 'react-router';
import { useTranslation } from 'react-i18next';
import {
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
} from '@/components/ui/command';
import { flattenNavGroups, visibleNavGroups } from '@/config/navigation';
import { useAuth } from '@/auth/AuthContext';
import {
  Plus,
  FileText,
  Package,
  Users,
  Settings,
} from 'lucide-react';

interface CommandPaletteProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

/** Quick navigation search (Ctrl/Cmd + K) limited to permitted pages. */
export function CommandPalette({ open, onOpenChange }: CommandPaletteProps) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const navigate = useNavigate();
  const flatItems = flattenNavGroups(visibleNavGroups(user));

  // Group consecutive pages back under their branch for readable headings.
  const sections: Array<{ key: string; titleKey: string; items: typeof flatItems }> = [];
  for (const entry of flatItems) {
    const last = sections[sections.length - 1];
    if (last && last.key === entry.groupKey) {
      last.items.push(entry);
    } else {
      sections.push({ key: entry.groupKey, titleKey: entry.groupTitleKey, items: [entry] });
    }
  }

  const go = (path: string) => {
    onOpenChange(false);
    navigate(path);
  };

  const quickActions = [
    { path: '/cases', icon: Plus, labelKey: 'cases.newCase' },
    { path: '/invoices', icon: FileText, labelKey: 'invoices.newInvoice' },
    { path: '/products', icon: Package, labelKey: 'products.newProduct' },
    { path: '/patients', icon: Users, labelKey: 'patients.newPatient' },
    { path: '/settings', icon: Settings, labelKey: 'settings.tabs.general' },
  ];

  return (
    <CommandDialog
      open={open}
      onOpenChange={onOpenChange}
      title={t('nav.quickSearch')}
      description={t('nav.quickSearchHint')}
    >
      <CommandInput placeholder={t('nav.quickSearchHint')} />
      <CommandList>
        <CommandEmpty>{t('nav.quickSearchEmpty')}</CommandEmpty>

        {/* Quick Actions */}
        <CommandGroup heading={t('nav.quickSearch')}>
          {quickActions.map((action) => {
            const Icon = action.icon;
            const label = t(action.labelKey);
            return (
              <CommandItem
                key={`action-${action.path}`}
                value={`action ${label} ${action.path}`}
                onSelect={() => go(action.path)}
              >
                <Icon className="me-2 h-4 w-4" />
                <span>{label}</span>
              </CommandItem>
            );
          })}
        </CommandGroup>

        <CommandSeparator />

        {/* Navigation Pages */}
        {sections.map((section) => (
          <CommandGroup key={section.key} heading={t(section.titleKey)}>
            {section.items.map(({ item }) => {
              const Icon = item.icon;
              const label = t(item.labelKey);
              return (
                <CommandItem
                  key={item.path}
                  value={`${label} ${item.path}`}
                  onSelect={() => go(item.path)}
                >
                  <Icon className="me-2 h-4 w-4" />
                  <span>{label}</span>
                </CommandItem>
              );
            })}
          </CommandGroup>
        ))}
      </CommandList>
    </CommandDialog>
  );
}