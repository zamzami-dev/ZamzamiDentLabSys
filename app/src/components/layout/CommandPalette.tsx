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
import { visibleNavGroups } from '@/config/navigation';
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
  const groups = visibleNavGroups(user);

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
        {groups.map((group) => (
          <CommandGroup key={group.titleKey} heading={t(group.titleKey)}>
            {group.items.map((item) => {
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