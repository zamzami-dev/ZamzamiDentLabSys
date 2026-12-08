/** FDI (ISO 3950) tooth helpers shared by the tooth picker and read-only displays. */

export type ToothType = 'incisor' | 'canine' | 'premolar' | 'molar';

export function isValidTooth(tooth: number): boolean {
  // Valid FDI: quadrant 1-4, position 1-8.
  return Number.isInteger(tooth) && tooth >= 11 && tooth <= 48 && tooth % 10 >= 1 && tooth % 10 <= 8;
}

/** Parses any tolerant string form ("11, 12", "11 / 21", "11،21") into a sorted list of FDI numbers. */
export function parseTeeth(value: string | null | undefined): number[] {
  const seen = new Set<number>();
  (value ?? '')
    .split(/[,\s/،|]+/)
    .map((part) => Number(part.trim()))
    .filter(isValidTooth)
    .forEach((tooth) => seen.add(tooth));
  return Array.from(seen).sort((a, b) => a - b);
}

export function toothType(tooth: number): ToothType {
  const position = tooth % 10;
  if (position <= 2) return 'incisor';
  if (position === 3) return 'canine';
  if (position <= 5) return 'premolar';
  return 'molar';
}

export type Quadrant = 'ur' | 'ul' | 'll' | 'lr';

/** FDI quadrant digit → Palmer quadrant key (1=UR, 2=UL, 3=LL, 4=LR). */
export function quadrantOf(tooth: number): Quadrant {
  const quadrant = Math.floor(tooth / 10);
  if (quadrant === 1) return 'ur';
  if (quadrant === 2) return 'ul';
  if (quadrant === 3) return 'll';
  return 'lr';
}

/** Palmer position (1–8) of an FDI tooth number. */
export function palmerPosition(tooth: number): number {
  return tooth % 10;
}

/** Visual state of a tooth in a read-only status chart. */
export type ToothState = 'healthy' | 'selected' | 'inProgress' | 'completed' | 'rework' | 'excluded';
