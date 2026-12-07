import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ExportButtons } from './ExportButtons';
import type { PrintColumn } from './types';

interface ExtractedTable {
  title: string;
  columns: PrintColumn[];
  rows: Record<string, unknown>[];
}

const ACTION_LABELS = new Set([
  'actions',
  'action',
  'إجراءات',
  'الإجراءات',
  'العمليات',
  'operations',
]);

function extractTable(table: HTMLTableElement, pageTitle: string): ExtractedTable | null {
  const headerCells = Array.from(table.querySelectorAll('thead th'));
  if (headerCells.length === 0) return null;

  const labels = headerCells.map((th) => (th.textContent || '').trim());
  const rawRows = Array.from(table.querySelectorAll('tbody tr')).map((tr) =>
    Array.from(tr.querySelectorAll('td')),
  );

  // Ignore action columns and columns that are empty in every row.
  const keepIndices: number[] = [];
  labels.forEach((label, idx) => {
    if (ACTION_LABELS.has(label.toLowerCase())) return;
    const hasValue = rawRows.some((cells) => {
      const cell = cells[idx];
      if (!cell) return false;
      if (cell.querySelector('button') && !(cell.textContent || '').trim()) return false;
      return (cell.textContent || '').trim().length > 0;
    });
    if (hasValue || rawRows.length === 0) keepIndices.push(idx);
  });

  if (keepIndices.length === 0) return null;

  const columns: PrintColumn[] = keepIndices.map((idx, order) => ({
    key: `c${order}`,
    label: labels[idx] || `#${idx + 1}`,
  }));

  const rows: Record<string, unknown>[] = [];
  for (const cells of rawRows) {
    // Skip loading/empty placeholder rows rendered as a single spanning cell
    if (cells.length === 1 && cells[0].colSpan > 1) continue;
    if (cells.length === 0) continue;

    const row: Record<string, unknown> = {};
    keepIndices.forEach((idx, order) => {
      row[`c${order}`] = (cells[idx]?.textContent || '').trim().replace(/\s+/g, ' ');
    });
    if (Object.values(row).some((v) => String(v).length > 0)) {
      rows.push(row);
    }
  }

  return { title: pageTitle, columns, rows };
}

/**
 * A slim toolbar that exports whichever data table is currently rendered.
 * It lives once in the app layout so every table page gets print/Excel/PDF
 * support automatically, without per-page wiring.
 */
export function TableExportBar() {
  const { t } = useTranslation();
  const [table, setTable] = useState<ExtractedTable | null>(null);

  useEffect(() => {
    const container = document.querySelector('main');
    if (!container) return;

    let frame = 0;
    const scan = () => {
      window.cancelAnimationFrame(frame);
      frame = window.requestAnimationFrame(() => {
        const el = container.querySelector('table');
        if (!el) {
          setTable(null);
          return;
        }
        const pageTitle =
          container.querySelector('h1')?.textContent?.trim() ||
          document.title ||
          'Report';
        const extracted = extractTable(el as HTMLTableElement, pageTitle);
        setTable((prev) => {
          if (
            prev &&
            prev.title === extracted?.title &&
            prev.columns.length === (extracted?.columns.length ?? 0) &&
            prev.rows.length === (extracted?.rows.length ?? 0) &&
            prev.rows[0]?.c0 === extracted?.rows[0]?.c0
          ) {
            return prev;
          }
          return extracted;
        });
      });
    };

    scan();
    const observer = new MutationObserver(scan);
    observer.observe(container, { childList: true, subtree: true, characterData: true });
    return () => {
      observer.disconnect();
      window.cancelAnimationFrame(frame);
    };
  }, []);

  const hasData = useMemo(() => Boolean(table && table.columns.length > 0), [table]);

  if (!hasData || !table) return null;

  return (
    <div className="mb-3 flex flex-wrap items-center justify-end gap-2">
      <span className="text-xs text-muted-foreground">{t('common.export')}:</span>
      <ExportButtons
        title={table.title}
        columns={table.columns}
        rows={table.rows}
        fileName={table.title}
        variant="outline"
        size="sm"
        compact
      />
    </div>
  );
}
