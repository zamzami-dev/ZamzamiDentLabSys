import { createContext, useContext } from 'react';
import type { LabSettingsDto } from '@/api/types';
import type { PrintOrientation, PrintPaperSize, PrintSettings } from './types';

export const DEFAULT_PRINT_SETTINGS: PrintSettings = {
  labName: 'DentalLab Pro',
  labNameAr: null,
  ownerName: '',
  ownerNameAr: null,
  logoURL: null,
  address: null,
  addressAr: null,
  city: null,
  cityAr: null,
  country: null,
  countryAr: null,
  phone: null,
  email: null,
  printHeaderText: null,
  printHeaderTextAr: null,
  printFooterText: null,
  printFooterTextAr: null,
  printShowLogo: true,
  printShowLabName: true,
  printShowAddress: true,
  printShowPhone: true,
  printShowEmail: true,
  printShowDate: true,
  printShowUserName: true,
  printShowPageNumbers: true,
  printPaperSize: 'A4',
  printOrientation: 'Portrait',
};

export function normalizePaperSize(value?: string | null): PrintPaperSize {
  if (value === 'A5' || value === 'Letter') return value;
  return 'A4';
}

export function normalizeOrientation(value?: string | null): PrintOrientation {
  if (value === 'Landscape') return 'Landscape';
  return 'Portrait';
}

export function mapLabDtoToPrintSettings(dto: LabSettingsDto): PrintSettings {
  return {
    labName: dto.labName || 'DentalLab Pro',
    labNameAr: dto.labNameAr ?? null,
    ownerName: dto.ownerName || '',
    ownerNameAr: dto.ownerNameAr ?? null,
    logoURL: dto.logoURL ?? null,
    address: dto.address ?? null,
    addressAr: dto.addressAr ?? null,
    city: dto.city ?? null,
    cityAr: dto.cityAr ?? null,
    country: dto.country ?? null,
    countryAr: dto.countryAr ?? null,
    phone: dto.phone ?? null,
    email: dto.email ?? null,
    printHeaderText: dto.printHeaderText ?? null,
    printHeaderTextAr: dto.printHeaderTextAr ?? null,
    printFooterText: dto.printFooterText ?? null,
    printFooterTextAr: dto.printFooterTextAr ?? null,
    printShowLogo: dto.printShowLogo ?? true,
    printShowLabName: dto.printShowLabName ?? true,
    printShowAddress: dto.printShowAddress ?? true,
    printShowPhone: dto.printShowPhone ?? true,
    printShowEmail: dto.printShowEmail ?? true,
    printShowDate: dto.printShowDate ?? true,
    printShowUserName: dto.printShowUserName ?? true,
    printShowPageNumbers: dto.printShowPageNumbers ?? true,
    printPaperSize: normalizePaperSize(dto.printPaperSize),
    printOrientation: normalizeOrientation(dto.printOrientation),
  };
}

export interface PrintSettingsContextValue {
  settings: PrintSettings;
  loading: boolean;
  refresh: () => Promise<void>;
  setFromDto: (dto: LabSettingsDto) => void;
}

export const PrintSettingsContext = createContext<PrintSettingsContextValue>({
  settings: DEFAULT_PRINT_SETTINGS,
  loading: false,
  refresh: async () => {},
  setFromDto: () => {},
});

export function usePrintSettings(): PrintSettingsContextValue {
  return useContext(PrintSettingsContext);
}
