import { useTranslation } from 'react-i18next';
import { useLanguage } from '@/hooks/useLanguage';
import { useFormat } from '@/hooks/useFormat';
import { useAuth } from '@/auth/AuthContext';
import { useNavigate } from 'react-router';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import {
  Search,
  Globe,
  Sun,
  Moon,
  Bell,
  User,
  LogOut,
  Menu,
  Settings,
  Check,
} from 'lucide-react';
import { useState, useEffect } from 'react';
import { notificationsService } from '@/api/services';
import type { NotificationDto } from '@/api/types';
import { CommandPalette } from './CommandPalette';

interface AppNavbarProps {
  sidebarOpen: boolean;
  onToggleSidebar: () => void;
}

const THEME_KEY = 'dentallab.theme';

function readTheme(): 'light' | 'dark' {
  try {
    const stored = localStorage.getItem(THEME_KEY);
    if (stored === 'light' || stored === 'dark') return stored;
  } catch {
    // ignore
  }
  return window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

export function AppNavbar({ sidebarOpen, onToggleSidebar }: AppNavbarProps) {
  const { t } = useTranslation();
  const { language, setLanguage } = useLanguage();
  const { dateTime } = useFormat();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [theme, setTheme] = useState<'light' | 'dark'>(readTheme);
  const [notifications, setNotifications] = useState<NotificationDto[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [searchOpen, setSearchOpen] = useState(false);

  const loadNotifications = async () => {
    try {
      const [items, count] = await Promise.all([
        notificationsService.list({ take: 8 }),
        notificationsService.unreadCount(),
      ]);
      setNotifications(items);
      setUnreadCount(count);
    } catch {
      // The navbar must never break the shell when notifications are unavailable.
    }
  };

  useEffect(() => {
    void loadNotifications();
    const timer = window.setInterval(() => void loadNotifications(), 60_000);
    return () => window.clearInterval(timer);
  }, []);

  const markRead = async (notification: NotificationDto) => {
    if (notification.isRead) return;
    try {
      await notificationsService.markRead(notification.notificationID);
      setNotifications((current) => current.map((item) =>
        item.notificationID === notification.notificationID ? { ...item, isRead: true } : item));
      setUnreadCount((count) => Math.max(0, count - 1));
    } catch {
      // Ignore; the next poll will resync.
    }
  };

  const markAllRead = async () => {
    try {
      await notificationsService.markAllRead();
      setNotifications((current) => current.map((item) => ({ ...item, isRead: true })));
      setUnreadCount(0);
    } catch {
      // Ignore; the next poll will resync.
    }
  };

  useEffect(() => {
    const root = window.document.documentElement;
    root.classList.remove('light', 'dark');
    root.classList.add(theme);
    try {
      localStorage.setItem(THEME_KEY, theme);
    } catch {
      // ignore
    }
  }, [theme]);

  useEffect(() => {
    const handler = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        setSearchOpen((current) => !current);
      }
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, []);

  const displayName = user?.fullName || user?.username || t('nav.profile');

  return (
    <>
      <header
        className={cn(
          'fixed start-0 end-0 top-0 z-30 flex h-16 items-center border-b border-border bg-card/80 px-4 backdrop-blur-md transition-[margin] duration-300',
          sidebarOpen ? 'lg:ms-64' : 'lg:ms-16',
        )}
      >
        <div className="flex w-full items-center justify-between gap-3">
          <div className="flex min-w-0 flex-1 items-center gap-3">
            {/* Mobile drawer toggle */}
            <Button
              variant="ghost"
              size="icon"
              onClick={onToggleSidebar}
              className="lg:hidden"
              aria-label={t('common.menu')}
            >
              <Menu className="h-5 w-5" />
            </Button>

            {/* Global quick search */}
            <button
              type="button"
              onClick={() => setSearchOpen(true)}
              className="flex h-9 w-full max-w-md items-center gap-2 rounded-md border border-input bg-background px-3 text-sm text-muted-foreground transition-colors hover:bg-accent"
            >
              <Search className="h-4 w-4 flex-shrink-0" />
              <span className="truncate">{t('nav.quickSearch')}</span>
              <kbd className="ms-auto hidden rounded border bg-muted px-1.5 py-0.5 text-[10px] font-medium sm:inline">
                Ctrl K
              </kbd>
            </button>
          </div>

          <div className="flex items-center gap-1 sm:gap-2">
            {/* Language menu */}
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button
                  variant="ghost"
                  size="icon"
                  title={t('common.switchLanguage')}
                >
                  <Globe className="h-5 w-5" />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="w-40">
                <DropdownMenuLabel>{t('common.language')}</DropdownMenuLabel>
                <DropdownMenuSeparator />
                <DropdownMenuItem onClick={() => setLanguage('ar')}>
                  <span className="flex-1">العربية</span>
                  {language === 'ar' && <Check className="ms-2 h-4 w-4" />}
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => setLanguage('en')}>
                  <span className="flex-1">English</span>
                  {language === 'en' && <Check className="ms-2 h-4 w-4" />}
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>

            {/* Theme toggle */}
            <Button
              variant="ghost"
              size="icon"
              onClick={() => setTheme((prev) => (prev === 'light' ? 'dark' : 'light'))}
              title={theme === 'light' ? t('common.darkMode') : t('common.lightMode')}
            >
              {theme === 'light' ? <Moon className="h-5 w-5" /> : <Sun className="h-5 w-5" />}
            </Button>

            {/* Notifications */}
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button variant="ghost" size="icon" className="relative">
                  <Bell className="h-5 w-5" />
                  {unreadCount > 0 && (
                    <span className="absolute -end-1 -top-1 flex h-5 w-5 items-center justify-center rounded-full bg-destructive text-xs font-medium text-destructive-foreground">
                      {unreadCount > 9 ? '9+' : unreadCount}
                    </span>
                  )}
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="w-80">
                <div className="flex items-center justify-between px-2">
                  <DropdownMenuLabel className="p-0">{t('common.notifications')}</DropdownMenuLabel>
                  {unreadCount > 0 && (
                    <button
                      type="button"
                      className="text-xs text-primary hover:underline"
                      onClick={(event) => { event.preventDefault(); void markAllRead(); }}
                    >
                      {t('common.markAllRead')}
                    </button>
                  )}
                </div>
                <DropdownMenuSeparator />
                {notifications.length === 0 ? (
                  <div className="p-4 text-center text-sm text-muted-foreground">
                    {t('common.noData')}
                  </div>
                ) : (
                  <div className="max-h-80 overflow-y-auto">
                    {notifications.map((notification) => (
                      <DropdownMenuItem
                        key={notification.notificationID}
                        className="flex flex-col items-start gap-0.5 py-2"
                        onClick={() => void markRead(notification)}
                      >
                        <span className={cn('text-sm', !notification.isRead && 'font-semibold')}>
                          {notification.title}
                        </span>
                        {notification.body && (
                          <span className="line-clamp-2 text-xs text-muted-foreground">{notification.body}</span>
                        )}
                        <span className="text-[10px] text-muted-foreground">
                          {dateTime(notification.createdAt)}
                        </span>
                      </DropdownMenuItem>
                    ))}
                  </div>
                )}
              </DropdownMenuContent>
            </DropdownMenu>

            {/* User profile */}
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button variant="ghost" className="gap-2">
                  <div className="flex h-8 w-8 items-center justify-center rounded-full bg-primary">
                    <User className="h-4 w-4 text-primary-foreground" />
                  </div>
                  <span className="hidden text-sm font-medium sm:inline">{displayName}</span>
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end">
                <DropdownMenuLabel>{displayName}</DropdownMenuLabel>
                <DropdownMenuSeparator />
                <DropdownMenuItem onClick={() => navigate('/settings')}>
                  <User className="me-2 h-4 w-4" />
                  {t('nav.profile')}
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => navigate('/settings')}>
                  <Settings className="me-2 h-4 w-4" />
                  {t('nav.settings')}
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem className="text-destructive" onClick={() => logout()}>
                  <LogOut className="me-2 h-4 w-4" />
                  {t('nav.logout')}
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </div>
        </div>
      </header>

      <CommandPalette open={searchOpen} onOpenChange={setSearchOpen} />
    </>
  );
}
