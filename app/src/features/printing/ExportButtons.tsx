import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Printer, FileSpreadsheet, FileText, Download, ChevronDown } from 'lucide-react';
import { usePrintSettings } from './printSettings';
import { printDocument } from './printDocument';
import { exportPdf } from './exportPdf';
import { exportExcel } from './exportExcel';
import type { PrintColumn, PrintDocumentModel, PrintOrientation, PrintPaperSize, PrintTotal } from './types';
import { useAuth } from '@/auth/AuthContext';

export interface ExportButtonsProps {
  title: string;
  subtitle?: string;
  columns: PrintColumn[];
  rows: Record<string, unknown>[];
  totals?: PrintTotal[];
  meta?: { label: string; value: string }[];
  notes?: string;
  fileName?: string;
  paperSize?: PrintPaperSize;
  orientation?: PrintOrientation;
  showPageNumbers?: boolean;
  variant?: 'default' | 'outline' | 'ghost' | 'secondary';
  size?: 'default' | 'sm' | 'lg' | 'icon';
  compact?: boolean;
}

export function ExportButtons({
  title,
  subtitle,
  columns,
  rows,
  totals,
  meta,
  notes,
  fileName,
  paperSize,
  orientation,
  showPageNumbers,
  variant = 'outline',
  size = 'sm',
  compact = false,
}: ExportButtonsProps) {
  const { t, i18n } = useTranslation();
  const { settings } = usePrintSettings();
  const { user } = useAuth();
  const [exporting, setExporting] = useState<string | null>(null);

  const getDocModel = (): PrintDocumentModel => ({
    title,
    subtitle,
    meta,
    sections: [
      {
        columns,
        rows,
        totals,
      },
    ],
    notes,
    fileName,
    paperSize,
    orientation,
    showPageNumbers,
  });

  const getRenderContext = () => ({
    settings,
    language: i18n.language || 'ar',
    userName: user?.fullName || user?.username,
  });

  const handlePrint = async () => {
    setExporting('print');
    try {
      await printDocument(getDocModel(), getRenderContext());
    } finally {
      setExporting(null);
    }
  };

  const handlePdf = async () => {
    setExporting('pdf');
    try {
      await exportPdf(getDocModel(), getRenderContext());
    } finally {
      setExporting(null);
    }
  };

  const handleExcel = async () => {
    setExporting('excel');
    try {
      await exportExcel(getDocModel(), getRenderContext());
    } finally {
      setExporting(null);
    }
  };

  if (compact) {
    return (
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant={variant} size={size} disabled={Boolean(exporting)} className="gap-1.5">
            <Download className="w-4 h-4" />
            <span className="hidden sm:inline">{t('common.export')}</span>
            <ChevronDown className="w-3.5 h-3.5 opacity-60" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">
          <DropdownMenuItem onClick={handlePrint} className="gap-2 cursor-pointer">
            <Printer className="w-4 h-4 text-primary" />
            <span>{t('common.print')}</span>
          </DropdownMenuItem>
          <DropdownMenuItem onClick={handlePdf} className="gap-2 cursor-pointer">
            <FileText className="w-4 h-4 text-red-600" />
            <span>PDF</span>
          </DropdownMenuItem>
          <DropdownMenuItem onClick={handleExcel} className="gap-2 cursor-pointer">
            <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
            <span>Excel</span>
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    );
  }

  return (
    <div className="flex items-center gap-1.5">
      <Button
        variant={variant}
        size={size}
        onClick={handlePrint}
        disabled={Boolean(exporting)}
        className="gap-1.5"
        title={t('common.print')}
      >
        <Printer className="w-4 h-4 text-primary" />
        <span className="hidden md:inline">{t('common.print')}</span>
      </Button>

      <Button
        variant={variant}
        size={size}
        onClick={handlePdf}
        disabled={Boolean(exporting)}
        className="gap-1.5"
        title="PDF"
      >
        <FileText className="w-4 h-4 text-red-600" />
        <span className="hidden md:inline">PDF</span>
      </Button>

      <Button
        variant={variant}
        size={size}
        onClick={handleExcel}
        disabled={Boolean(exporting)}
        className="gap-1.5"
        title="Excel"
      >
        <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
        <span className="hidden md:inline">Excel</span>
      </Button>
    </div>
  );
}
