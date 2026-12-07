import type { ReactNode } from 'react';
import { Card, CardContent } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { cn } from '@/lib/utils';

export const filterControlClass =
  'h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring';

interface FilterBarProps {
  children: ReactNode;
  actions?: ReactNode;
}

/** Shared filter shell so every list page uses the same spacing and controls. */
export function FilterBar({ children, actions }: FilterBarProps) {
  return (
    <Card>
      <CardContent className="flex flex-wrap items-end gap-3 p-4">
        {children}
        {actions && <div className="ms-auto flex items-center gap-2">{actions}</div>}
      </CardContent>
    </Card>
  );
}

interface FilterFieldProps {
  label: string;
  htmlFor?: string;
  children: ReactNode;
  className?: string;
}

export function FilterField({ label, htmlFor, children, className }: FilterFieldProps) {
  return (
    <div className={cn('min-w-40 flex-1 space-y-1 sm:max-w-56', className)}>
      <Label htmlFor={htmlFor} className="text-xs text-muted-foreground">
        {label}
      </Label>
      {children}
    </div>
  );
}
