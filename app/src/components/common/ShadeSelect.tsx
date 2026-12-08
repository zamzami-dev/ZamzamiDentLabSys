import { useMemo } from 'react';
import type { ShadeDto } from '@/api/types';

const selectClassName =
  'flex h-9 w-full rounded-md border border-input bg-transparent px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:opacity-50';

export interface ShadeSelectProps {
  shades: ShadeDto[];
  /** Selected shade id as a string ('' when nothing is selected). */
  value: string;
  onChange: (value: string, shade: ShadeDto | undefined) => void;
  placeholder?: string;
  disabled?: boolean;
  id?: string;
  className?: string;
  /** Label used when the current value is not part of the loaded catalogue. */
  fallbackLabel?: string;
}

/**
 * Shade picker grouped by shade system. The API already returns the
 * VITA 3D-MASTER guide first in its official order, so grouping keeps that order.
 */
export function ShadeSelect({
  shades,
  value,
  onChange,
  placeholder,
  disabled,
  id,
  className,
  fallbackLabel,
}: ShadeSelectProps) {
  const groups = useMemo(() => {
    const bySystem = new Map<string, ShadeDto[]>();
    for (const shade of shades) {
      const list = bySystem.get(shade.system);
      if (list) list.push(shade);
      else bySystem.set(shade.system, [shade]);
    }
    return Array.from(bySystem.entries());
  }, [shades]);

  const isKnown = value !== '' && shades.some((shade) => String(shade.shadeID) === value);

  return (
    <select
      id={id}
      value={value}
      disabled={disabled}
      className={className ?? selectClassName}
      onChange={(event) => {
        const next = event.target.value;
        onChange(next, shades.find((shade) => String(shade.shadeID) === next));
      }}
    >
      <option value="">{placeholder ?? '—'}</option>
      {value !== '' && !isKnown && <option value={value}>{fallbackLabel || value}</option>}
      {groups.map(([system, list]) => (
        <optgroup key={system} label={system}>
          {list.map((shade) => (
            <option key={shade.shadeID} value={shade.shadeID}>
              {shade.shadeCode}
            </option>
          ))}
        </optgroup>
      ))}
    </select>
  );
}
