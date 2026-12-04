import { cn } from '@/lib/utils';

const UPPER_RIGHT = [18, 17, 16, 15, 14, 13, 12, 11];
const UPPER_LEFT = [21, 22, 23, 24, 25, 26, 27, 28];
const LOWER_RIGHT = [48, 47, 46, 45, 44, 43, 42, 41];
const LOWER_LEFT = [31, 32, 33, 34, 35, 36, 37, 38];

export function ToothPicker({
  value,
  onChange,
  disabled,
  isRTL,
}: {
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  isRTL?: boolean;
}) {
  const selected = new Set(
    value
      .split(',')
      .map((part) => Number(part.trim()))
      .filter((part) => Number.isFinite(part) && part > 0),
  );

  const toggle = (tooth: number) => {
    const next = new Set(selected);
    if (next.has(tooth)) next.delete(tooth);
    else next.add(tooth);
    onChange(Array.from(next).sort((a, b) => a - b).join(','));
  };

  const renderTooth = (tooth: number) => (
    <button
      key={tooth}
      type="button"
      disabled={disabled}
      onClick={() => toggle(tooth)}
      className={cn(
        'h-8 w-8 rounded-md border text-xs font-medium transition-colors',
        selected.has(tooth)
          ? 'bg-primary text-primary-foreground border-primary'
          : 'bg-background hover:bg-accent border-input',
        disabled && 'opacity-50 cursor-not-allowed',
      )}
      aria-pressed={selected.has(tooth)}
      aria-label={String(tooth)}
    >
      {tooth}
    </button>
  );

  return (
    <div className={cn('space-y-2', isRTL && 'direction-rtl')}>
      <div className="flex flex-wrap items-center justify-center gap-1">
        {UPPER_RIGHT.map(renderTooth)}
        <span className="w-px h-8 bg-border mx-1" />
        {UPPER_LEFT.map(renderTooth)}
      </div>
      <div className="flex flex-wrap items-center justify-center gap-1">
        {LOWER_RIGHT.map(renderTooth)}
        <span className="w-px h-8 bg-border mx-1" />
        {LOWER_LEFT.map(renderTooth)}
      </div>
      <p className="text-xs text-muted-foreground text-center">
        {value || '—'}
      </p>
    </div>
  );
}
