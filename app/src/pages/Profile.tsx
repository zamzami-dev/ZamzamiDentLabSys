import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { useAuth } from '@/auth/AuthContext';
import {
  AtSign,
  Building2,
  Hash,
  KeyRound,
  Mail,
  Settings,
  Shield,
  User,
} from 'lucide-react';

function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  // For non-Latin scripts (e.g. Arabic) a single glyph reads better as an avatar initial.
  if (!/^[A-Za-z]/.test(parts[0])) return parts[0].slice(0, 1);
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export default function Profile() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const navigate = useNavigate();

  const name = user?.fullName || user?.username || '';

  const details = [
    { key: 'username', icon: AtSign, value: user?.username },
    { key: 'email', icon: Mail, value: user?.email },
    { key: 'role', icon: Shield, value: user?.roleName },
    { key: 'lab', icon: Building2, value: user?.labName },
  ].filter((item) => Boolean(item.value));

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">{t('nav.profile')}</h1>
        <p className="text-sm text-muted-foreground">{t('profile.subtitle')}</p>
      </div>

      <Card>
        <CardContent className="flex flex-col items-start gap-4 p-6 sm:flex-row sm:items-center">
          <div className="flex h-16 w-16 shrink-0 items-center justify-center rounded-full bg-primary text-xl font-bold text-primary-foreground">
            {initials(name)}
          </div>
          <div className="min-w-0 flex-1 space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="truncate text-lg font-semibold">{name || '—'}</h2>
              {user?.roleName && <Badge variant="secondary">{user.roleName}</Badge>}
            </div>
            {user?.username && (
              <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
                <AtSign className="h-3.5 w-3.5" />
                {user.username}
              </p>
            )}
            {user?.labName && (
              <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
                <Building2 className="h-3.5 w-3.5" />
                {user.labName}
              </p>
            )}
          </div>
          <Button variant="outline" className="gap-2" onClick={() => navigate('/settings')}>
            <Settings className="h-4 w-4" />
            {t('profile.goToSettings')}
          </Button>
        </CardContent>
      </Card>

      <div className="grid gap-6 md:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2 text-base">
              <User className="h-4 w-4" />
              {t('profile.accountInfo')}
            </CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            {details.map(({ key, icon: Icon, value }) => (
              <div key={key} className="flex items-start gap-3">
                <Icon className="mt-0.5 h-4 w-4 shrink-0 text-muted-foreground" />
                <div className="min-w-0">
                  <p className="text-xs text-muted-foreground">{t(`profile.fields.${key}`)}</p>
                  <p className="truncate text-sm font-medium">{value}</p>
                </div>
              </div>
            ))}
            <div className="flex items-start gap-3 border-t border-border pt-4">
              <Hash className="mt-0.5 h-4 w-4 shrink-0 text-muted-foreground" />
              <div className="min-w-0">
                <p className="text-xs text-muted-foreground">{t('profile.fields.userId')}</p>
                <p className="text-sm font-medium tabular-nums">{user?.userID ?? '—'}</p>
              </div>
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2 text-base">
              <KeyRound className="h-4 w-4" />
              {t('profile.permissions')}
              <Badge variant="outline" className="ms-auto tabular-nums">
                {user?.permissions.length ?? 0}
              </Badge>
            </CardTitle>
          </CardHeader>
          <CardContent>
            {user && user.permissions.length > 0 ? (
              <div className="flex max-h-60 flex-wrap gap-1.5 overflow-y-auto pe-1">
                {user.permissions.map((permission) => (
                  <Badge key={permission} variant="outline" className="font-mono text-[10px] font-normal">
                    {permission}
                  </Badge>
                ))}
              </div>
            ) : (
              <p className="text-sm text-muted-foreground">{t('profile.noPermissions')}</p>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
