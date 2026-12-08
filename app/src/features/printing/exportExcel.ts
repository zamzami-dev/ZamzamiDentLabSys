import type { PrintDocumentModel, PrintPaperSize, PrintRenderContext } from './types';
import {
  downloadBlob,
  escapeExcelHeader,
  formatDateTime,
  resolveAssetUrl,
  safeFileName,
  todayStamp,
  toText,
} from './utils';

function mapPaperSize(size: PrintPaperSize): number {
  if (size === 'A5') return 11;
  if (size === 'Letter') return 1;
  return 9; // A4
}

type ExcelJSGlobal = { Workbook: new () => ExcelJSWorkbook };

// The ExcelJS runtime is loaded from a vendored script, so only the small
// surface this exporter uses needs to be typed locally. This keeps the build
// independent from the npm package (and its bundled type definitions).
interface ExcelJSColor {
  argb?: string;
}
interface ExcelJSFont {
  name?: string;
  size?: number;
  bold?: boolean;
  italic?: boolean;
  color?: ExcelJSColor;
}
interface ExcelJSAlignment {
  horizontal?: 'left' | 'center' | 'right';
  vertical?: 'top' | 'middle' | 'bottom';
  wrapText?: boolean;
}
interface ExcelJSBorderEdge {
  style?: string;
  color?: ExcelJSColor;
}
interface ExcelJSBorder {
  top?: ExcelJSBorderEdge;
  bottom?: ExcelJSBorderEdge;
  left?: ExcelJSBorderEdge;
  right?: ExcelJSBorderEdge;
}
interface ExcelJSFill {
  type?: string;
  pattern?: string;
  fgColor?: ExcelJSColor;
}
interface ExcelJSCell {
  value: unknown;
  font: ExcelJSFont;
  alignment: ExcelJSAlignment;
  border: ExcelJSBorder;
  fill: ExcelJSFill;
}
interface ExcelJSRow {
  height: number;
  getCell(col: number): ExcelJSCell;
}
interface ExcelJSColumn {
  width: number;
}
interface ExcelJSImageRange {
  tl: { col: number; row: number };
  ext: { width: number; height: number };
}
interface ExcelJSWorksheetOptions {
  views?: { rightToLeft?: boolean }[];
  pageSetup?: {
    paperSize?: number;
    orientation?: 'portrait' | 'landscape';
    fitToPage?: boolean;
    fitToWidth?: number;
    fitToHeight?: number;
    margins?: {
      left?: number;
      right?: number;
      top?: number;
      bottom?: number;
      header?: number;
      footer?: number;
    };
  };
}
interface ExcelJSWorksheet {
  headerFooter: Record<string, string>;
  mergeCells(top: number, left: number, bottom: number, right: number): void;
  getCell(row: number, col: number): ExcelJSCell;
  getRow(row: number): ExcelJSRow;
  addImage(imageId: number, range: ExcelJSImageRange): void;
  getColumn(col: number): ExcelJSColumn;
}
interface ExcelJSWorkbook {
  creator: string;
  created: Date;
  addWorksheet(name: string, options?: ExcelJSWorksheetOptions): ExcelJSWorksheet;
  addImage(image: { buffer: ArrayBuffer; extension: string }): number;
  xlsx: { writeBuffer(): Promise<ArrayBuffer> };
}

function loadExcelJs(): Promise<ExcelJSGlobal> {
  const globalWindow = window as unknown as { ExcelJS?: ExcelJSGlobal };
  if (globalWindow.ExcelJS) return Promise.resolve(globalWindow.ExcelJS);

  return new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = new URL('vendor/exceljs.min.js', document.baseURI).href;
    script.async = true;
    script.onload = () => {
      if (globalWindow.ExcelJS) resolve(globalWindow.ExcelJS);
      else reject(new Error('ExcelJS failed to load.'));
    };
    script.onerror = () => reject(new Error('ExcelJS failed to load.'));
    document.head.appendChild(script);
  });
}

async function fetchLogoPngBytes(url: string): Promise<ArrayBuffer | null> {
  try {
    const response = await fetch(url, { mode: 'cors' });
    if (!response.ok) return null;
    const blob = await response.blob();
    if (blob.type === 'image/png') {
      return await blob.arrayBuffer();
    }
    const bitmap = await createImageBitmap(blob);
    const canvas = document.createElement('canvas');
    canvas.width = bitmap.width;
    canvas.height = bitmap.height;
    const ctx = canvas.getContext('2d');
    if (!ctx) {
      bitmap.close();
      return null;
    }
    ctx.drawImage(bitmap, 0, 0);
    bitmap.close();
    const pngBlob = await new Promise<Blob | null>((resolve) =>
      canvas.toBlob((b) => resolve(b), 'image/png'),
    );
    return pngBlob ? await pngBlob.arrayBuffer() : null;
  } catch {
    return null;
  }
}

export async function exportExcel(
  docModel: PrintDocumentModel,
  ctx: PrintRenderContext,
): Promise<void> {
  const ExcelJS = await loadExcelJs();

  const { settings, language, userName } = ctx;
  const isRtl = language === 'ar';
  const workbook = new ExcelJS.Workbook();
  workbook.creator = userName || settings.labName || 'DentalLab Pro';
  workbook.created = new Date();

  const paperSize = docModel.paperSize ?? settings.printPaperSize ?? 'A4';
  const orientation = (docModel.orientation ?? settings.printOrientation ?? 'Portrait').toLowerCase() as
    | 'portrait'
    | 'landscape';
  const showPageNumbers = docModel.showPageNumbers ?? settings.printShowPageNumbers;

  const maxCols = Math.max(
    4,
    ...docModel.sections.map((s) => s.columns.length),
  );

  const sheetName = safeFileName(docModel.title, 'Report').slice(0, 31);
  const sheet = workbook.addWorksheet(sheetName, {
    views: [{ rightToLeft: isRtl }],
    pageSetup: {
      paperSize: mapPaperSize(paperSize),
      orientation,
      fitToPage: true,
      fitToWidth: 1,
      fitToHeight: 0,
      margins: {
        left: 0.4,
        right: 0.4,
        top: 0.85,
        bottom: 0.7,
        header: 0.3,
        footer: 0.3,
      },
    },
  });

  // Native Excel repeating header & footer on every printed page
  const addressParts = [settings.address, settings.city, settings.country].filter(Boolean).join('، ');
  const contactBits: string[] = [];
  if (settings.printShowAddress && addressParts) contactBits.push(addressParts);
  if (settings.printShowPhone && settings.phone) contactBits.push(settings.phone);
  if (settings.printShowEmail && settings.email) contactBits.push(settings.email);

  const printedAt = formatDateTime(new Date(), language);
  const headerLeft = settings.printShowLabName && settings.labName
    ? `&B${escapeExcelHeader(settings.labName)}&B`
    : '';
  const headerCenter = settings.printHeaderText
    ? escapeExcelHeader(settings.printHeaderText)
    : contactBits.length
      ? escapeExcelHeader(contactBits.join(' • '))
      : '';
  const headerRight = settings.printShowDate
    ? escapeExcelHeader(printedAt)
    : '';

  const footerLeftParts: string[] = [];
  if (settings.printFooterText) footerLeftParts.push(settings.printFooterText);
  if (settings.printShowUserName && userName) {
    footerLeftParts.push(`${isRtl ? 'المستخدم' : 'User'}: ${userName}`);
  }
  const footerLeft = escapeExcelHeader(footerLeftParts.join(' | '));
  const footerRight = showPageNumbers
    ? `${isRtl ? 'صفحة' : 'Page'} &P ${isRtl ? 'من' : 'of'} &N`
    : '';

  const oddHeader = `${headerLeft ? `&L${headerLeft}` : ''}${headerCenter ? `&C${headerCenter}` : ''}${headerRight ? `&R${headerRight}` : ''}`;
  const oddFooter = `${footerLeft ? `&L${footerLeft}` : ''}${footerRight ? `&R${footerRight}` : ''}`;

  sheet.headerFooter = {
    oddHeader,
    evenHeader: oddHeader,
    oddFooter,
    evenFooter: oddFooter,
  };

  let currentRow = 1;

  // Optional embedded logo in top header block
  const logoSrc = settings.printShowLogo ? resolveAssetUrl(settings.logoURL) : null;
  if (logoSrc) {
    const logoBytes = await fetchLogoPngBytes(logoSrc);
    if (logoBytes) {
      const imageId = workbook.addImage({
        buffer: logoBytes,
        extension: 'png',
      });
      sheet.addImage(imageId, {
        tl: { col: 0, row: 0 },
        ext: { width: 90, height: 42 },
      });
    }
  }

  // Visible lab header banner
  if (settings.printShowLabName && settings.labName) {
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const cell = sheet.getCell(currentRow, 1);
    cell.value = settings.labName;
    cell.font = { name: 'Arial', size: 14, bold: true, color: { argb: 'FF1E3A8A' } };
    cell.alignment = { horizontal: 'center', vertical: 'middle' };
    sheet.getRow(currentRow).height = 24;
    currentRow++;
  }

  if (contactBits.length > 0) {
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const cell = sheet.getCell(currentRow, 1);
    cell.value = contactBits.join('  •  ');
    cell.font = { name: 'Arial', size: 9, color: { argb: 'FF475569' } };
    cell.alignment = { horizontal: 'center', vertical: 'middle' };
    currentRow++;
  }

  if (settings.printHeaderText) {
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const cell = sheet.getCell(currentRow, 1);
    cell.value = settings.printHeaderText;
    cell.font = { name: 'Arial', size: 10, italic: true, color: { argb: 'FF1E293B' } };
    cell.alignment = { horizontal: 'center', vertical: 'middle' };
    currentRow++;
  }

  // Document title
  sheet.mergeCells(currentRow, 1, currentRow, maxCols);
  const titleCell = sheet.getCell(currentRow, 1);
  titleCell.value = docModel.title;
  titleCell.font = { name: 'Arial', size: 13, bold: true, color: { argb: 'FF0F172A' } };
  titleCell.alignment = { horizontal: isRtl ? 'right' : 'left', vertical: 'middle' };
  titleCell.border = { bottom: { style: 'medium', color: { argb: 'FF1E3A8A' } } };
  sheet.getRow(currentRow).height = 22;
  currentRow++;

  if (docModel.subtitle) {
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const subCell = sheet.getCell(currentRow, 1);
    subCell.value = docModel.subtitle;
    subCell.font = { name: 'Arial', size: 10, color: { argb: 'FF475569' } };
    subCell.alignment = { horizontal: isRtl ? 'right' : 'left', vertical: 'middle' };
    currentRow++;
  }

  // Metadata rows (2 items per row across columns)
  if (docModel.meta && docModel.meta.length > 0) {
    currentRow++;
    for (let i = 0; i < docModel.meta.length; i += 2) {
      const pair = docModel.meta.slice(i, i + 2);
      const text = pair.map((m) => `${m.label}: ${m.value || '—'}`).join('     |     ');
      sheet.mergeCells(currentRow, 1, currentRow, maxCols);
      const cell = sheet.getCell(currentRow, 1);
      cell.value = text;
      cell.font = { name: 'Arial', size: 10, color: { argb: 'FF334155' } };
      cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFF8FAFC' } };
      cell.alignment = { horizontal: isRtl ? 'right' : 'left', vertical: 'middle' };
      currentRow++;
    }
  }

  const colMaxLengths = new Array<number>(maxCols).fill(14);

  for (const section of docModel.sections) {
    currentRow++;

    if (section.title) {
      sheet.mergeCells(currentRow, 1, currentRow, maxCols);
      const secCell = sheet.getCell(currentRow, 1);
      secCell.value = section.title;
      secCell.font = { name: 'Arial', size: 11, bold: true, color: { argb: 'FF1E3A8A' } };
      secCell.alignment = { horizontal: isRtl ? 'right' : 'left', vertical: 'middle' };
      currentRow++;
    }

    // Table headers
    const headerRow = sheet.getRow(currentRow);
    headerRow.height = 22;
    section.columns.forEach((col, idx) => {
      const cell = headerRow.getCell(idx + 1);
      cell.value = col.label;
      cell.font = { name: 'Arial', size: 10, bold: true, color: { argb: 'FFFFFFFF' } };
      cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF1E3A8A' } };
      cell.alignment = {
        horizontal: col.align === 'center' ? 'center' : col.align === 'end' ? (isRtl ? 'left' : 'right') : isRtl ? 'right' : 'left',
        vertical: 'middle',
      };
      cell.border = {
        top: { style: 'thin', color: { argb: 'FF1E3A8A' } },
        bottom: { style: 'thin', color: { argb: 'FF1E3A8A' } },
        left: { style: 'thin', color: { argb: 'FF1E3A8A' } },
        right: { style: 'thin', color: { argb: 'FF1E3A8A' } },
      };
      colMaxLengths[idx] = Math.max(colMaxLengths[idx] ?? 14, col.label.length + 4);
    });
    currentRow++;

    // Data rows
    section.rows.forEach((row, rIdx) => {
      const dataRow = sheet.getRow(currentRow);
      section.columns.forEach((col, cIdx) => {
        const raw = row[col.key];
        const formatted = col.format ? col.format(raw, row) : toText(raw);
        const cell = dataRow.getCell(cIdx + 1);
        cell.value = formatted || '—';
        cell.font = { name: 'Arial', size: 10, color: { argb: 'FF0F172A' } };
        if (rIdx % 2 === 1) {
          cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFF8FAFC' } };
        }
        cell.alignment = {
          horizontal: col.align === 'center' ? 'center' : col.align === 'end' ? (isRtl ? 'left' : 'right') : isRtl ? 'right' : 'left',
          vertical: 'middle',
          wrapText: true,
        };
        cell.border = {
          top: { style: 'thin', color: { argb: 'FFCBD5E1' } },
          bottom: { style: 'thin', color: { argb: 'FFCBD5E1' } },
          left: { style: 'thin', color: { argb: 'FFCBD5E1' } },
          right: { style: 'thin', color: { argb: 'FFCBD5E1' } },
        };
        colMaxLengths[cIdx] = Math.max(colMaxLengths[cIdx] ?? 14, (formatted || '').length + 3);
      });
      currentRow++;
    });

    // Section totals
    if (section.totals && section.totals.length > 0) {
      const labelCol = Math.max(1, section.columns.length - 1);
      const valCol = Math.max(2, section.columns.length);
      for (const total of section.totals) {
        const tRow = sheet.getRow(currentRow);
        const lCell = tRow.getCell(labelCol);
        const vCell = tRow.getCell(valCol);
        lCell.value = total.label;
        vCell.value = total.value;
        const font = {
          name: 'Arial',
          size: 10,
          bold: Boolean(total.bold),
          color: { argb: total.bold ? 'FF1E3A8A' : 'FF0F172A' },
        };
        lCell.font = font;
        vCell.font = font;
        lCell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFF1F5F9' } };
        vCell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFF1F5F9' } };
        currentRow++;
      }
    }
  }

  if (docModel.notes) {
    currentRow++;
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const noteCell = sheet.getCell(currentRow, 1);
    noteCell.value = `${isRtl ? 'ملاحظات' : 'Notes'}: ${docModel.notes}`;
    noteCell.font = { name: 'Arial', size: 10, color: { argb: 'FF92400E' } };
    noteCell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFFFFBEB' } };
    currentRow++;
  }

  if (settings.printFooterText) {
    currentRow++;
    sheet.mergeCells(currentRow, 1, currentRow, maxCols);
    const ftrCell = sheet.getCell(currentRow, 1);
    ftrCell.value = settings.printFooterText;
    ftrCell.font = { name: 'Arial', size: 9, italic: true, color: { argb: 'FF475569' } };
    ftrCell.alignment = { horizontal: 'center', vertical: 'middle' };
  }

  for (let i = 0; i < maxCols; i++) {
    sheet.getColumn(i + 1).width = Math.min(44, Math.max(12, colMaxLengths[i] ?? 16));
  }

  const buffer = await workbook.xlsx.writeBuffer();
  const blob = new Blob([buffer], {
    type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
  });
  const baseName = safeFileName(docModel.fileName || docModel.title, 'export');
  downloadBlob(blob, `${baseName}-${todayStamp()}.xlsx`);
}
