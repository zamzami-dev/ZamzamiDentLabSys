import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { Printer, FileSpreadsheet, FileText } from 'lucide-react';
import { useAuth } from '@/auth/AuthContext';
import { usePrintSettings } from './printSettings';
import { printDocument } from './printDocument';
import { exportPdf } from './exportPdf';
import { exportExcel } from './exportExcel';
import type { PrintDocumentModel } from './types';

export interface DocumentActionsProps {
  document: PrintDocumentModel;
  variant?: 'default' | 'outline' | 'ghost' | 'secondary';
  size?: 'default' | 'sm' | 'lg' | 'icon';
  showLabels?: boolean;
}

/**
 * Print / PDF / Excel actions for a fully built document model
 * (invoice, voucher, statement...). Tables should use ExportButtons instead.
 */
export function DocumentActions({
  document: docModel,
  variant = 'outline',
  size = 'sm',
  showLabels = false,
}: DocumentActionsProps) {
  const { t, i18n } = useTranslation();
  const { settings } = usePrintSettings();
  const { user } = useAuth();
  const [busy, setBusy] = useState<string | null>(null);

  const ctx = {
    settings,
    language: i18n.language || 'ar',
    userName: user?.fullName || user?.username,
  };

  const run = async (key: string, action: () => Promise<void>) => {
    setBusy(key);
    try {
      await action();
    } finally {
      setBusy(null);
    }
  };

  return (
    <div className="flex items-center gap-1.5">
      <Button
        variant={variant}
        size={size}
        disabled={Boolean(busy)}
        onClick={() => void run('print', () => printDocument(docModel, ctx))}
        title={t('common.print')}
        className="gap-1.5"
      >
        <Printer className="w-4 h-4 text-primary" />
        {showLabels && <span>{t('common.print')}</span>}
      </Button>
      <Button
        variant={variant}
        size={size}
        disabled={Boolean(busy)}
        onClick={() => void run('pdf', () => exportPdf(docModel, ctx))}
        title="PDF"
        className="gap-1.5"
      >
        <FileText className="w-4 h-4 text-red-600" />
        {showLabels && <span>PDF</span>}
      </Button>
      <Button
        variant={variant}
        size={size}
        disabled={Boolean(busy)}
        onClick={() => void run('excel', () => exportExcel(docModel, ctx))}
        title="Excel"
        className="gap-1.5"
      >
        <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
        {showLabels && <span>Excel</span>}
      </Button>
    </div>
  );
}
