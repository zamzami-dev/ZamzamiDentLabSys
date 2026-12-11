import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useLocation } from 'react-router';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useAuth } from '@/auth/AuthContext';
import { ApiError, getErrorMessage } from '@/api/client';
import { FlaskConical } from 'lucide-react';

export default function Login() {
  const { t } = useTranslation();
  const { login, loading } = useAuth();
  const navigate = useNavigate();
  const location = useLocation() as { state?: { from?: { pathname?: string } } };

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [labId, setLabId] = useState('1');
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});

  const validate = () => {
    const next: Record<string, string> = {};
    if (!username.trim()) {
      next.username = t('validation.required', { field: t('login.username') });
    }
    if (!password) {
      next.password = t('validation.required', { field: t('login.password') });
    }
    const labIdNumber = Number(labId);
    if (!labId.trim() || !Number.isFinite(labIdNumber) || labIdNumber <= 0) {
      next.labId = t('validation.invalidLab');
    }
    return next;
  };

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);

    const nextErrors = validate();
    setFieldErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      const first = ['username', 'password', 'labId'].find((name) => nextErrors[name]);
      if (first) document.getElementById(first)?.focus();
      return;
    }

    try {
      await login(username.trim(), password, Number(labId));
      const redirectTo = location.state?.from?.pathname || '/';
      navigate(redirectTo, { replace: true });
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? t('login.invalidCredentials') : getErrorMessage(err));
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-background p-4">
      <Card className="w-full max-w-md">
        <CardHeader className="text-center">
          <div className="mx-auto mb-3 w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center">
            <FlaskConical className="w-6 h-6 text-primary" />
          </div>
          <CardTitle className="text-xl">DentalLab Pro</CardTitle>
          <p className="text-sm text-muted-foreground mt-1">{t('login.tagline')}</p>
        </CardHeader>
        <CardContent>
          <form onSubmit={handleSubmit} noValidate className="space-y-4">
            {error && (
              <div className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive whitespace-pre-wrap">
                {error}
              </div>
            )}

            <div className="space-y-2">
              <Label htmlFor="username">{t('login.username')}</Label>
              <Input
                id="username"
                value={username}
                onChange={(e) => {
                  setUsername(e.target.value);
                  if (fieldErrors.username) setFieldErrors((prev) => ({ ...prev, username: '' }));
                }}
                autoComplete="username"
                disabled={loading}
                aria-invalid={Boolean(fieldErrors.username)}
                aria-describedby={fieldErrors.username ? 'username-error' : undefined}
              />
              {fieldErrors.username && (
                <p id="username-error" className="text-xs text-destructive">{fieldErrors.username}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="password">{t('login.password')}</Label>
              <Input
                id="password"
                type="password"
                value={password}
                onChange={(e) => {
                  setPassword(e.target.value);
                  if (fieldErrors.password) setFieldErrors((prev) => ({ ...prev, password: '' }));
                }}
                autoComplete="current-password"
                disabled={loading}
                aria-invalid={Boolean(fieldErrors.password)}
                aria-describedby={fieldErrors.password ? 'password-error' : undefined}
              />
              {fieldErrors.password && (
                <p id="password-error" className="text-xs text-destructive">{fieldErrors.password}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="labId">{t('login.labId')}</Label>
              <Input
                id="labId"
                type="number"
                value={labId}
                onChange={(e) => {
                  setLabId(e.target.value);
                  if (fieldErrors.labId) setFieldErrors((prev) => ({ ...prev, labId: '' }));
                }}
                disabled={loading}
                aria-invalid={Boolean(fieldErrors.labId)}
                aria-describedby={fieldErrors.labId ? 'labId-error' : undefined}
              />
              {fieldErrors.labId && (
                <p id="labId-error" className="text-xs text-destructive">{fieldErrors.labId}</p>
              )}
            </div>

            <Button type="submit" className="w-full" disabled={loading}>
              {loading ? t('login.signingIn') : t('login.signIn')}
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
