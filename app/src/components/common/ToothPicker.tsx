import { useTranslation } from 'react-i18next';
import { Check, RotateCcw, X } from 'lucide-react';
import { cn } from '@/lib/utils';
import {
  palmerPosition,
  parseTeeth,
  quadrantOf,
  toothType,
  type Quadrant,
  type ToothState,
} from '@/lib/teeth';

/**
 * Palmer notation chart (FDI numbers are still stored in the value string).
 * Quadrants: UR = upper right, UL = upper left, LL = lower left, LR = lower right.
 * Rows are laid out RTL: quadrant pairs face each other across the midline.
 */
const UPPER_RIGHT = [18, 17, 16, 15, 14, 13, 12, 11];
const UPPER_LEFT = [21, 22, 23, 24, 25, 26, 27, 28];
const LOWER_RIGHT = [48, 47, 46, 45, 44, 43, 42, 41];
const LOWER_LEFT = [31, 32, 33, 34, 35, 36, 37, 38];

const UPPER_TEETH = [...UPPER_RIGHT, ...UPPER_LEFT];
const LOWER_TEETH = [...LOWER_RIGHT, ...LOWER_LEFT];
const ALL_TEETH = [...UPPER_TEETH, ...LOWER_TEETH];

const QUADRANT_CODES: Record<Quadrant, string> = { ur: 'UR', ul: 'UL', ll: 'LL', lr: 'LR' };

const QUADRANT_CHIP_STYLES: Record<Quadrant, string> = {
  ur: 'bg-sky-100 text-sky-800 ring-sky-200 dark:bg-sky-900/30 dark:text-sky-300 dark:ring-sky-800',
  ul: 'bg-indigo-100 text-indigo-800 ring-indigo-200 dark:bg-indigo-900/30 dark:text-indigo-300 dark:ring-indigo-800',
  ll: 'bg-amber-100 text-amber-800 ring-amber-200 dark:bg-amber-900/30 dark:text-amber-300 dark:ring-amber-800',
  lr: 'bg-emerald-100 text-emerald-800 ring-emerald-200 dark:bg-emerald-900/30 dark:text-emerald-300 dark:ring-emerald-800',
};

export function ToothPicker({
  value,
  onChange,
  disabled,
  compact = false,
  className,
}: {
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  /** Tighter rendering for dense forms (hides tooth-type and side captions). */
  compact?: boolean;
  className?: string;
}) {
  const { t } = useTranslation();
  const selected = new Set(parseTeeth(value));
  const selectedList = parseTeeth(value);

  const commit = (next: Set<number>) => {
    onChange(Array.from(next).sort((a, b) => a - b).join(','));
  };

  const toggle = (tooth: number) => {
    if (disabled) return;
    const next = new Set(selected);
    if (next.has(tooth)) next.delete(tooth);
    else next.add(tooth);
    commit(next);
  };

  const addMany = (teeth: number[]) => {
    if (disabled) return;
    const next = new Set(selected);
    teeth.forEach((tooth) => next.add(tooth));
    commit(next);
  };

  const toothTitle = (tooth: number) =>
    `${t(`toothPicker.quadrants.${quadrantOf(tooth)}`)} ${palmerPosition(tooth)} — ${t(
      `toothPicker.types.${toothType(tooth)}`,
    )} (FDI ${tooth})`;

  const renderTooth = (tooth: number, arch: 'upper' | 'lower') => {
    const isSelected = selected.has(tooth);
    return (
      <button
        key={tooth}
        type="button"
        disabled={disabled}
        onClick={() => toggle(tooth)}
        aria-pressed={isSelected}
        aria-label={toothTitle(tooth)}
        title={toothTitle(tooth)}
        className={cn(
          'relative flex shrink-0 flex-col items-center justify-center gap-0.5 border font-semibold tabular-nums transition-all duration-150',
          compact ? 'h-9 w-7 text-[11px]' : 'h-11 w-8 text-sm',
          arch === 'upper'
            ? compact
              ? 'rounded-t-lg rounded-b-sm'
              : 'rounded-t-xl rounded-b-md'
            : compact
              ? 'rounded-b-lg rounded-t-sm'
              : 'rounded-b-xl rounded-t-md',
          isSelected
            ? 'border-primary bg-primary text-primary-foreground shadow-sm'
            : 'border-input bg-background text-foreground/80 hover:border-primary/50 hover:bg-accent hover:text-accent-foreground',
          disabled && 'cursor-not-allowed opacity-50',
        )}
      >
        <span>{palmerPosition(tooth)}</span>
        {!compact && (
          <span
            className={cn(
              'text-[8px] font-normal leading-none',
              isSelected ? 'text-primary-foreground/80' : 'text-muted-foreground',
            )}
          >
            {t(`toothPicker.types.${toothType(tooth)}`)}
          </span>
        )}
        {isSelected && !compact && (
          <Check className="absolute end-0.5 top-0.5 h-2.5 w-2.5 text-primary-foreground" />
        )}
      </button>
    );
  };

  const renderArch = (right: number[], left: number[], arch: 'upper' | 'lower') => (
    <div className="min-w-max">
      {!compact && (
        <div className="mb-0.5 flex items-center justify-between px-1 text-[10px] text-muted-foreground">
          <span>{t('toothPicker.right')}</span>
          <span>{t('toothPicker.left')}</span>
        </div>
      )}
      <div className="flex items-center justify-center gap-1">
        <div className="flex items-center gap-0.5 sm:gap-1">
          {right.map((tooth) => renderTooth(tooth, arch))}
        </div>
        <div
          className={cn(
            'mx-1.5 w-px border-s border-dashed border-border',
            compact ? 'h-9' : 'h-11',
          )}
          aria-hidden
        />
        <div className="flex items-center gap-0.5 sm:gap-1">
          {left.map((tooth) => renderTooth(tooth, arch))}
        </div>
      </div>
      <div className="mt-0.5 text-center text-[10px] font-medium text-muted-foreground">
        {t(arch === 'upper' ? 'toothPicker.upper' : 'toothPicker.lower')}
      </div>
    </div>
  );

  const quickButton =
    'h-6 rounded-full border border-border bg-background px-2 text-[10px] font-medium text-muted-foreground transition-colors hover:border-primary/40 hover:bg-accent hover:text-accent-foreground disabled:pointer-events-none disabled:opacity-50';

  return (
    <div
      className={cn(
        'space-y-2.5 rounded-xl border border-border bg-muted/20 p-2.5 sm:p-3',
        className,
      )}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-1.5">
          <span className="text-xs font-medium">{t('toothPicker.title')}</span>
          <span
            className={cn(
              'rounded-full px-2 py-0.5 text-[10px] font-semibold tabular-nums',
              selectedList.length > 0
                ? 'bg-primary/10 text-primary'
                : 'bg-muted text-muted-foreground',
            )}
          >
            {t('toothPicker.selected', { count: selectedList.length })}
          </span>
        </div>
        <div className="flex flex-wrap items-center gap-1">
          <button
            type="button"
            className={quickButton}
            disabled={disabled}
            onClick={() => addMany(UPPER_TEETH)}
          >
            {t('toothPicker.quickUpper')}
          </button>
          <button
            type="button"
            className={quickButton}
            disabled={disabled}
            onClick={() => addMany(LOWER_TEETH)}
          >
            {t('toothPicker.quickLower')}
          </button>
          <button
            type="button"
            className={quickButton}
            disabled={disabled}
            onClick={() => addMany(ALL_TEETH)}
          >
            {t('toothPicker.quickAll')}
          </button>
          <button
            type="button"
            className={cn(
              quickButton,
              'text-destructive hover:border-destructive/40 hover:bg-destructive/10 hover:text-destructive',
            )}
            disabled={disabled || selectedList.length === 0}
            onClick={() => commit(new Set())}
          >
            {t('toothPicker.clear')}
          </button>
        </div>
      </div>

      <div className="overflow-x-auto pb-0.5">
        <div className="space-y-2">
          {renderArch(UPPER_RIGHT, UPPER_LEFT, 'upper')}
          {renderArch(LOWER_RIGHT, LOWER_LEFT, 'lower')}
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-1 border-t border-border/70 pt-2">
        {selectedList.length === 0 ? (
          <span className="text-[11px] text-muted-foreground">{t('toothPicker.none')}</span>
        ) : (
          selectedList.map((tooth) => {
            const quadrant = quadrantOf(tooth);
            return (
              <span
                key={tooth}
                title={toothTitle(tooth)}
                className="inline-flex items-center gap-1 rounded-full bg-primary/10 py-0.5 pe-1 ps-2 text-[11px] font-semibold text-foreground"
              >
                {palmerPosition(tooth)}
                <span className="text-[8px] font-bold uppercase tracking-wide text-muted-foreground">
                  {QUADRANT_CODES[quadrant]}
                </span>
                <button
                  type="button"
                  disabled={disabled}
                  onClick={() => toggle(tooth)}
                  aria-label={`${t('toothPicker.remove')} ${tooth}`}
                  className="rounded-full p-0.5 text-muted-foreground transition-colors hover:bg-destructive/10 hover:text-destructive disabled:pointer-events-none"
                >
                  <X className="h-2.5 w-2.5" />
                </button>
              </span>
            );
          })
        )}
      </div>
    </div>
  );
}

/**
 * Read-only rendering of a tooth-numbers string as compact Palmer chips.
 * The four quadrants are colour-coded, so "1 UR" and "1 UL" stay distinguishable.
 */
export function ToothNumbersDisplay({
  value,
  className,
  size = 'default',
}: {
  value: string | null | undefined;
  className?: string;
  size?: 'default' | 'sm';
}) {
  const { t } = useTranslation();
  const teeth = parseTeeth(value);

  if (teeth.length === 0) {
    return <span className={cn('text-muted-foreground', className)}>—</span>;
  }

  return (
    <span className={cn('inline-flex flex-wrap items-center gap-1', className)}>
      {teeth.map((tooth) => {
        const quadrant = quadrantOf(tooth);
        return (
          <span
            key={tooth}
            title={`${t(`toothPicker.quadrants.${quadrant}`)} ${palmerPosition(tooth)} (FDI ${tooth})`}
            className={cn(
              'inline-flex items-center justify-center gap-0.5 rounded-md font-semibold tabular-nums ring-1 ring-inset',
              size === 'sm' ? 'h-5 min-w-5 px-1 text-[10px]' : 'h-6 min-w-6 px-1.5 text-[11px]',
              QUADRANT_CHIP_STYLES[quadrant],
            )}
          >
            {palmerPosition(tooth)}
            <span className="text-[7px] font-bold uppercase opacity-70">
              {QUADRANT_CODES[quadrant]}
            </span>
          </span>
        );
      })}
    </span>
  );
}

const TOOTH_STATE_STYLES: Record<ToothState, string> = {
  healthy:
    'border-emerald-200 bg-emerald-50 text-emerald-800 dark:border-emerald-800/60 dark:bg-emerald-950/40 dark:text-emerald-300',
  selected:
    'border-orange-200 bg-orange-50 text-orange-800 dark:border-orange-800/60 dark:bg-orange-950/40 dark:text-orange-300',
  inProgress:
    'border-amber-200 bg-amber-50 text-amber-800 dark:border-amber-800/60 dark:bg-amber-950/40 dark:text-amber-300',
  completed:
    'border-emerald-300 bg-emerald-100 text-emerald-900 dark:border-emerald-700 dark:bg-emerald-900/60 dark:text-emerald-200',
  rework:
    'border-dashed border-red-300 bg-red-50 text-red-700 dark:border-red-800 dark:bg-red-950/40 dark:text-red-300',
  excluded:
    'border-muted bg-muted/40 text-muted-foreground/60 line-through dark:bg-muted/20',
};

const TOOTH_STATES: ToothState[] = [
  'healthy',
  'selected',
  'inProgress',
  'completed',
  'rework',
  'excluded',
];

/**
 * Read-only coloured Palmer chart summarising the state of every tooth in a case.
 * `states` is keyed by FDI number; any tooth without an entry is shown as healthy.
 */
export function ToothStatusChart({
  states,
  className,
  showLegend = true,
}: {
  states: Record<number, ToothState>;
  className?: string;
  showLegend?: boolean;
}) {
  const { t } = useTranslation();

  const stateOf = (tooth: number): ToothState => states[tooth] ?? 'healthy';

  const toothTitle = (tooth: number) =>
    `${t(`toothPicker.quadrants.${quadrantOf(tooth)}`)} ${palmerPosition(tooth)} — ${t(
      `toothPicker.states.${stateOf(tooth)}`,
    )}`;

  const renderTooth = (tooth: number, arch: 'upper' | 'lower') => {
    const state = stateOf(tooth);
    return (
      <div
        key={tooth}
        title={toothTitle(tooth)}
        aria-label={toothTitle(tooth)}
        className={cn(
          'relative flex h-9 w-7 shrink-0 flex-col items-center justify-center gap-0.5 border text-[11px] font-semibold tabular-nums',
          arch === 'upper' ? 'rounded-t-lg rounded-b-sm' : 'rounded-b-lg rounded-t-sm',
          TOOTH_STATE_STYLES[state],
        )}
      >
        <span>{palmerPosition(tooth)}</span>
        {state === 'completed' && (
          <Check className="absolute end-0.5 top-0.5 h-2.5 w-2.5" aria-hidden />
        )}
        {state === 'rework' && (
          <RotateCcw className="absolute end-0.5 top-0.5 h-2.5 w-2.5" aria-hidden />
        )}
      </div>
    );
  };

  const renderArch = (right: number[], left: number[], arch: 'upper' | 'lower') => (
    <div className="min-w-max">
      <div className="flex items-center justify-center gap-0.5 sm:gap-1">
        <div className="flex items-center gap-0.5 sm:gap-1">
          {right.map((tooth) => renderTooth(tooth, arch))}
        </div>
        <div
          className="mx-1.5 h-9 w-px border-s border-dashed border-border"
          aria-hidden
        />
        <div className="flex items-center gap-0.5 sm:gap-1">
          {left.map((tooth) => renderTooth(tooth, arch))}
        </div>
      </div>
      <div className="mt-0.5 text-center text-[10px] font-medium text-muted-foreground">
        {t(arch === 'upper' ? 'toothPicker.upper' : 'toothPicker.lower')}
      </div>
    </div>
  );

  return (
    <div className={cn('space-y-2.5 rounded-xl border border-border bg-muted/20 p-2.5 sm:p-3', className)}>
      <div className="flex items-center gap-1.5">
        <span className="text-xs font-medium">{t('toothPicker.statusMap')}</span>
      </div>

      <div className="overflow-x-auto pb-0.5">
        <div className="space-y-2">
          {renderArch(UPPER_RIGHT, UPPER_LEFT, 'upper')}
          {renderArch(LOWER_RIGHT, LOWER_LEFT, 'lower')}
        </div>
      </div>

      {showLegend && (
        <div className="flex flex-wrap items-center gap-x-3 gap-y-1 border-t border-border/70 pt-2">
          {TOOTH_STATES.map((state) => (
            <span key={state} className="inline-flex items-center gap-1 text-[10px] text-muted-foreground">
              <span
                className={cn(
                  'inline-block h-3 w-3 rounded-sm border',
                  TOOTH_STATE_STYLES[state],
                )}
                aria-hidden
              />
              {t(`toothPicker.states.${state}`)}
            </span>
          ))}
        </div>
      )}
    </div>
  );
}
