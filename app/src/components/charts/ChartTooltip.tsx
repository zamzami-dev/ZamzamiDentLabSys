import { cn } from '@/lib/utils';
import { Tooltip, type TooltipProps } from 'recharts';

interface ChartTooltipProps {
  className?: string;
  formatter?: TooltipProps<never, never>['formatter'];
}

export function ChartTooltip({ className, formatter }: ChartTooltipProps) {
  const contentStyle = {
    backgroundColor: 'hsl(var(--card))',
    border: '1px solid hsl(var(--border))',
    borderRadius: '8px',
    boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1)',
  };

  return (
    <Tooltip
      contentStyle={contentStyle}
      formatter={formatter}
      wrapperClassName={cn('z-50', className)}
    />
  );
}