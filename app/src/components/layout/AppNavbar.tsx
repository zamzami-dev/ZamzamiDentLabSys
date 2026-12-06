import { useTranslation } from 'react-i18next';
import { useLanguage } from '@/hooks/useLanguage';
import { useAuth } from '@/auth/AuthContext';
import { useNavigate } from 'react-router';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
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
} from 'lucide-react';
import { useState, useEffect } from 'react';
import { notificationsService } from '@/api/services';
import type { NotificationDto } from '@/api/types';

interface AppNavbarProps {
  sidebarOpen: boolean;
  onToggleSidebar: () => void;
}

export function AppNavbar({ sidebarOpen, onToggleSidebar }: AppNavbarProps) {
  const { t } = useTranslation();
  const { isRTL, toggleLanguage } = useLanguage();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [theme, setTheme] = useState<'light' | 'dark'>('light');
  const [notifications, setNotifications] = useState<NotificationDto[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);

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
  }, [theme]);

  const toggleTheme = () => {
    setTheme((prev) => (prev === 'light' ? 'dark' : 'light'));
  };

  return (
    <header className="fixed top-0 right-0 left-0 h-16 bg-card/80 backdrop-blur-md border-b border-border z-30 flex items-center px-4">
      <div className={cn(
        'flex items-center justify-between w-full',
        isRTL ? 'mr-64' : 'ml-64',
        !sidebarOpen && (isRTL ? 'mr-16' : 'ml-16')
      )}>
        <div className="flex items-center gap-4 flex-1">
          {/* Mobile menu toggle */}
          <Button
            variant="ghost"
            size="icon"
            onClick={onToggleSidebar}
            className="lg:hidden"
          >
            <Menu className="w-5 h-5" />
          </Button>

          {/* Search */}
          <div className="relative w-full max-w-md">
            <Search className={cn(
              'absolute top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground',
              isRTL ? 'right-3' : 'left-3'
            )} />
            <Input
              placeholder={t('common.search')}
              className={cn(
                'bg-background',
                isRTL ? 'pr-10' : 'pl-10'
              )}
            />
          </div>
        </div>

        <div className="flex items-center gap-2">
          {/* Language Toggle */}
          <Button
            variant="ghost"
            size="icon"
            onClick={toggleLanguage}
            title={isRTL ? 'Switch to English' : 'التبديل إلى العربية'}
          >
            <Globe className="w-5 h-5" />
          </Button>

          {/* Theme Toggle */}
          <Button
            variant="ghost"
            size="icon"
            onClick={toggleTheme}
            title={theme === 'light' ? t('common.darkMode') : t('common.lightMode')}
          >
            {theme === 'light' ? (
              <Moon className="w-5 h-5" />
            ) : (
              <Sun className="w-5 h-5" />
            )}
          </Button>

          {/* Notifications */}
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button variant="ghost" size="icon" className="relative">
                <Bell className="w-5 h-5" />
                {unreadCount > 0 && (
                  <span className="absolute -top-1 -right-1 w-5 h-5 bg-destructive text-destructive-foreground rounded-full text-xs flex items-center justify-center font-medium">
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
                <div className="p-4 text-sm text-muted-foreground text-center">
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
                        <span className="text-xs text-muted-foreground line-clamp-2">{notification.body}</span>
                      )}
                      <span className="text-[10px] text-muted-foreground">
                        {new Date(notification.createdAt).toLocaleString()}
                      </span>
                    </DropdownMenuItem>
                  ))}
                </div>
              )}
            </DropdownMenuContent>
          </DropdownMenu>

          {/* User Profile */}
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button variant="ghost" className="gap-2">
                <div className="w-8 h-8 rounded-full bg-primary flex items-center justify-center">
                  <User className="w-4 h-4 text-primary-foreground" />
                </div>
                <span className="hidden sm:inline text-sm font-medium">
                  {user?.fullName || user?.username || 'User'}
                </span>
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end">
              <DropdownMenuLabel>{user?.fullName || user?.username || 'User'}</DropdownMenuLabel>
              <DropdownMenuSeparator />
              <DropdownMenuItem onClick={() => navigate('/settings')}>
                <User className="w-4 h-4 mr-2" />
                {t('nav.profile')}
              </DropdownMenuItem>
              <DropdownMenuItem onClick={() => navigate('/settings')}>
                <Settings className="w-4 h-4 mr-2" />
                {t('nav.settings')}
              </DropdownMenuItem>
              <DropdownMenuSeparator />
              <DropdownMenuItem
                className="text-destructive"
                onClick={() => {
                  logout();
                }}
              >
                <LogOut className="w-4 h-4 mr-2" />
                {t('nav.logout')}
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>
        </div>
      </div>
    </header>
  );
}
