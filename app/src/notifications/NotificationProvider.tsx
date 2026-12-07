import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
  type HubConnection,
} from '@microsoft/signalr';
import { useTranslation } from 'react-i18next';
import { toast } from 'sonner';
import { HUB_URL, TOKEN_KEY } from '@/api/client';
import { notificationsService } from '@/api/services';
import type { NotificationDto } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';

interface NotificationContextValue {
  notifications: NotificationDto[];
  unreadCount: number;
  connected: boolean;
  loading: boolean;
  refresh: () => Promise<void>;
  markRead: (id: number) => Promise<void>;
  markAllRead: () => Promise<void>;
}

const NotificationContext = createContext<NotificationContextValue | undefined>(undefined);

/** Maximum number of notifications kept in the navbar dropdown. */
const DROPDOWN_SIZE = 8;

type TranslateFn = (key: string, options?: Record<string, unknown>) => string;

/** Renders a notification from its template key when translations are available. */
export function formatNotification(notification: NotificationDto, t: TranslateFn) {
  let data: Record<string, unknown> = {};
  if (notification.templateData) {
    try {
      data = JSON.parse(notification.templateData) as Record<string, unknown>;
    } catch {
      data = {};
    }
  }

  const templateKey = notification.templateKey;
  if (templateKey) {
    const title = t(`notifications.templates.${templateKey}.title`, { ...data, defaultValue: '' });
    const body = t(`notifications.templates.${templateKey}.body`, { ...data, defaultValue: '' });
    if (title) {
      return { title, body: body || notification.body || '' };
    }
  }

  return { title: notification.title, body: notification.body ?? '' };
}

export function NotificationProvider({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();
  const { t, i18n } = useTranslation();
  const [notifications, setNotifications] = useState<NotificationDto[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [connected, setConnected] = useState(false);
  const [loading, setLoading] = useState(false);
  const connectionRef = useRef<HubConnection | null>(null);

  const refresh = useCallback(async () => {
    if (!isAuthenticated) return;
    setLoading(true);
    try {
      const [items, count] = await Promise.all([
        notificationsService.list({ take: DROPDOWN_SIZE }),
        notificationsService.unreadCount(),
      ]);
      setNotifications(items);
      setUnreadCount(count);
    } catch {
      // The shell must keep working even when the notification API is down.
    } finally {
      setLoading(false);
    }
  }, [isAuthenticated]);

  const markRead = useCallback(async (id: number) => {
    try {
      await notificationsService.markRead(id);
      setNotifications((current) => current.map((item) =>
        item.notificationID === id ? { ...item, isRead: true } : item));
      setUnreadCount((count) => Math.max(0, count - 1));
    } catch {
      // Ignore; the realtime event or next refresh will resync.
    }
  }, []);

  const markAllRead = useCallback(async () => {
    try {
      await notificationsService.markAllRead();
      setNotifications((current) => current.map((item) => ({ ...item, isRead: true })));
      setUnreadCount(0);
    } catch {
      // Ignore; the realtime event or next refresh will resync.
    }
  }, []);

  // Connect the SignalR hub whenever a user session exists.
  useEffect(() => {
    if (!isAuthenticated) {
      setConnected(false);
      setNotifications([]);
      setUnreadCount(0);
      return;
    }

    let disposed = false;
    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => localStorage.getItem(TOKEN_KEY) ?? '',
      })
      .withAutomaticReconnect([0, 2_000, 5_000, 10_000, 30_000])
      .configureLogging(import.meta.env.DEV ? LogLevel.Warning : LogLevel.Error)
      .build();

    connectionRef.current = connection;

    const handleNotification = (notification: NotificationDto) => {
      setNotifications((current) => {
        if (current.some((item) => item.notificationID === notification.notificationID)) {
          return current;
        }
        return [notification, ...current].slice(0, DROPDOWN_SIZE);
      });
      if (!notification.isRead) setUnreadCount((count) => count + 1);

      const { title, body } = formatNotification(notification, t);
      toast(title, body ? { description: body } : undefined);
    };

    const handleRead = (payload: { notificationId: number; unreadCount: number }) => {
      setNotifications((current) => current.map((item) =>
        item.notificationID === payload.notificationId ? { ...item, isRead: true } : item));
      setUnreadCount(payload.unreadCount);
    };

    const handleAllRead = () => {
      setNotifications((current) => current.map((item) => ({ ...item, isRead: true })));
      setUnreadCount(0);
    };

    connection.on('notification', handleNotification);
    connection.on('notificationRead', handleRead);
    connection.on('allRead', handleAllRead);
    connection.onreconnecting(() => setConnected(false));
    connection.onreconnected(() => {
      setConnected(true);
      void refresh();
    });
    connection.onclose(() => setConnected(false));

    const start = async () => {
      try {
        await connection.start();
        if (!disposed) setConnected(true);
      } catch {
        if (!disposed) setConnected(false);
      }
    };

    void refresh();
    void start();

    return () => {
      disposed = true;
      connectionRef.current = null;
      connection.off('notification', handleNotification);
      connection.off('notificationRead', handleRead);
      connection.off('allRead', handleAllRead);
      void connection.stop();
    };
  }, [isAuthenticated, refresh, t, i18n.language]);

  // Polling remains a fallback while the realtime connection is unavailable.
  useEffect(() => {
    if (!isAuthenticated) return;
    const timer = window.setInterval(() => {
      if (connectionRef.current?.state !== HubConnectionState.Connected) void refresh();
    }, 60_000);
    return () => window.clearInterval(timer);
  }, [isAuthenticated, refresh]);

  const value = useMemo<NotificationContextValue>(
    () => ({ notifications, unreadCount, connected, loading, refresh, markRead, markAllRead }),
    [notifications, unreadCount, connected, loading, refresh, markRead, markAllRead],
  );

  return (
    <NotificationContext.Provider value={value}>{children}</NotificationContext.Provider>
  );
}

export function useNotifications(): NotificationContextValue {
  const ctx = useContext(NotificationContext);
  if (!ctx) throw new Error('useNotifications must be used within NotificationProvider');
  return ctx;
}
