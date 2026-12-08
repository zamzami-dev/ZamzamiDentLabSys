export type PrintPaperSize = 'A4' | 'A5' | 'Letter';
export type PrintOrientation = 'Portrait' | 'Landscape';
export type PrintAlign = 'start' | 'center' | 'end';

export interface PrintSettings {
  labName: string;
  labNameAr?: string | null;
  ownerName: string;
  ownerNameAr?: string | null;
  logoURL?: string | null;
  address?: string | null;
  addressAr?: string | null;
  city?: string | null;
  cityAr?: string | null;
  country?: string | null;
  countryAr?: string | null;
  phone?: string | null;
  email?: string | null;
  printHeaderText?: string | null;
  printHeaderTextAr?: string | null;
  printFooterText?: string | null;
  printFooterTextAr?: string | null;
  printShowLogo: boolean;
  printShowLabName: boolean;
  printShowAddress: boolean;
  printShowPhone: boolean;
  printShowEmail: boolean;
  printShowDate: boolean;
  printShowUserName: boolean;
  printShowPageNumbers: boolean;
  printPaperSize: PrintPaperSize;
  printOrientation: PrintOrientation;
}

export interface PrintColumn {
  key: string;
  label: string;
  align?: PrintAlign;
  format?: (value: unknown, row: Record<string, unknown>) => string;
}

export interface PrintTotal {
  label: string;
  value: string;
  bold?: boolean;
}

export interface PrintSection {
  title?: string;
  columns: PrintColumn[];
  rows: Record<string, unknown>[];
  totals?: PrintTotal[];
  emptyText?: string;
}

export interface PrintMetaItem {
  label: string;
  value: string;
}

export interface PrintDocumentModel {
  title: string;
  subtitle?: string;
  meta?: PrintMetaItem[];
  sections: PrintSection[];
  notes?: string;
  signatures?: string[];
  fileName?: string;
  orientation?: PrintOrientation;
  paperSize?: PrintPaperSize;
  showPageNumbers?: boolean;
}

export interface PrintRenderContext {
  settings: PrintSettings;
  language: string;
  userName?: string;
}
