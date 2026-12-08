import { useTranslation } from 'react-i18next';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { Loader2, AlertTriangle } from 'lucide-react';

export function LoadingState({ label }: { label?: string }) {
  const { t } = useTranslation();
  return (
    <div className="flex flex-col items-center justify-center py-12 text-muted-foreground gap-3">
      <Loader2 className="w-6 h-6 animate-spin" />
      <p className="text-sm">{label ?? t('common.loading')}</p>
    </div>
  );
}

export function ErrorState({
  message,
  onRetry,
}: {
  message: string;
  onRetry?: () => void;
}) {
  const { t } = useTranslation();
  return (
    <Card className="border-destructive/40">
      <CardContent className="p-6 flex flex-col items-center gap-3 text-center">
        <AlertTriangle className="w-6 h-6 text-destructive" />
        <p className="text-sm text-destructive whitespace-pre-wrap">{message}</p>
        {onRetry && (
          <Button variant="outline" size="sm" onClick={onRetry}>
            {t('common.retry')}
          </Button>
        )}
      </CardContent>
    </Card>
  );
}

export function EmptyState({ message, className }: { message?: string; className?: string }) {
  const { t } = useTranslation();
  return (
    <div className={cn('py-8 text-center text-muted-foreground text-sm', className)}>
      {message ?? t('common.noData')}
    </div>
  );
}

// Re-export the enhanced EmptyState with action support
export { EmptyState as EmptyStateWithAction } from './EmptyState';
