import type { PrintColumn, PrintDocumentModel, PrintRenderContext } from './types';
import { escapeHtml, formatDateTime, resolveAssetUrl, toText } from './utils';

export interface BuildPrintHtmlOptions {
  usePagedJs?: boolean;
  previewMode?: boolean;
  fontCss?: string;
  pagedScriptUrl?: string;
}

export function collectCairoFontCss(): string {
  const rules: string[] = [];
  try {
    for (const sheet of Array.from(document.styleSheets)) {
      let cssRules: CSSRuleList;
      try {
        cssRules = sheet.cssRules;
      } catch {
        continue;
      }
      for (const rule of Array.from(cssRules)) {
        if (rule instanceof CSSFontFaceRule) {
          const text = rule.cssText;
          if (/cairo/i.test(text)) {
            const baseHref = sheet.href || window.location.href;
            const resolved = text.replace(/url\((['"]?)([^)'"]+)\1\)/gi, (_m, q, rawUrl: string) => {
              if (/^(data:|blob:|https?:)/i.test(rawUrl)) return `url(${q}${rawUrl}${q})`;
              try {
                return `url(${q}${new URL(rawUrl, baseHref).href}${q})`;
              } catch {
                return `url(${q}${rawUrl}${q})`;
              }
            });
            rules.push(resolved);
          }
        }
      }
    }
  } catch {
    // Ignore stylesheet inspection errors
  }
  return rules.join('\n');
}

function alignToCss(align?: 'start' | 'center' | 'end'): string {
  if (align === 'center') return 'center';
  if (align === 'end') return 'end';
  return 'start';
}

function renderCellValue(col: PrintColumn, row: Record<string, unknown>): string {
  const raw = row[col.key];
  const formatted = col.format ? col.format(raw, row) : toText(raw);
  return escapeHtml(formatted || '—');
}

function buildHeaderBlock(ctx: PrintRenderContext): string {
  const { settings, language } = ctx;
  const logoSrc = settings.printShowLogo ? resolveAssetUrl(settings.logoURL) : null;

  const enAddressParts = [settings.address, settings.city, settings.country].filter(Boolean).join(', ');
  const arAddressParts = [
    settings.addressAr || settings.address,
    settings.cityAr || settings.city,
    settings.countryAr || settings.country,
  ].filter(Boolean).join('، ');

  const enContactItems: string[] = [];
  if (settings.printShowAddress && enAddressParts) {
    enContactItems.push(`<span>${escapeHtml(enAddressParts)}</span>`);
  }
  if (settings.printShowPhone && settings.phone) {
    enContactItems.push(`<span dir="ltr">${escapeHtml(settings.phone)}</span>`);
  }
  if (settings.printShowEmail && settings.email) {
    enContactItems.push(`<span dir="ltr">${escapeHtml(settings.email)}</span>`);
  }

  const arContactItems: string[] = [];
  if (settings.printShowAddress && arAddressParts) {
    arContactItems.push(`<span>${escapeHtml(arAddressParts)}</span>`);
  }
  if (settings.printShowPhone && settings.phone) {
    arContactItems.push(`<span dir="ltr">${escapeHtml(settings.phone)}</span>`);
  }
  if (settings.printShowEmail && settings.email) {
    arContactItems.push(`<span dir="ltr">${escapeHtml(settings.email)}</span>`);
  }

  const enName = settings.printShowLabName ? settings.labName : '';
  const arName = settings.printShowLabName ? settings.labNameAr || settings.labName : '';
  const enHeader = settings.printHeaderText;
  const arHeader = settings.printHeaderTextAr || settings.printHeaderText;

  const hasEnBlock = Boolean(enName) || enContactItems.length > 0 || Boolean(enHeader);
  const hasArBlock = Boolean(arName) || arContactItems.length > 0 || Boolean(arHeader);

  if (!logoSrc && !hasEnBlock && !hasArBlock) {
    return '<div class="running-header running-header-empty"></div>';
  }

  const printedAt = formatDateTime(new Date(), language);
  const dateLabel = language === 'ar' ? 'تاريخ الطباعة' : 'Printed';

  return `
    <div class="running-header">
      <div class="hdr-row">
        <div class="hdr-col hdr-en" dir="ltr">
          ${enName ? `<div class="hdr-lab-name">${escapeHtml(enName)}</div>` : ''}
          ${enContactItems.length ? `<div class="hdr-contact">${enContactItems.join(' <span class="sep">•</span> ')}</div>` : ''}
          ${enHeader ? `<div class="hdr-custom">${escapeHtml(enHeader)}</div>` : ''}
        </div>
        <div class="hdr-center">
          ${logoSrc ? `<img class="hdr-logo" src="${escapeHtml(logoSrc)}" alt="Logo" />` : ''}
          ${settings.printShowDate ? `<div class="hdr-date">${escapeHtml(dateLabel)}: ${escapeHtml(printedAt)}</div>` : ''}
        </div>
        <div class="hdr-col hdr-ar" dir="rtl">
          ${arName ? `<div class="hdr-lab-name">${escapeHtml(arName)}</div>` : ''}
          ${arContactItems.length ? `<div class="hdr-contact">${arContactItems.join(' <span class="sep">•</span> ')}</div>` : ''}
          ${arHeader ? `<div class="hdr-custom">${escapeHtml(arHeader)}</div>` : ''}
        </div>
      </div>
    </div>
  `;
}

function buildFooterBlock(ctx: PrintRenderContext, doc: PrintDocumentModel, isPagedJs: boolean): string {
  const { settings, language, userName } = ctx;
  const showPageNumbers = doc.showPageNumbers ?? settings.printShowPageNumbers;
  const printedByLabel = language === 'ar' ? 'المستخدم' : 'Printed by';
  const dateLabel = language === 'ar' ? 'التاريخ' : 'Date';
  const printedAt = formatDateTime(new Date(), language);

  const metaParts: string[] = [];
  if (settings.printShowUserName && userName) {
    metaParts.push(`<span>${escapeHtml(printedByLabel)}: ${escapeHtml(userName)}</span>`);
  }
  if (settings.printShowDate) {
    metaParts.push(`<span>${escapeHtml(dateLabel)}: ${escapeHtml(printedAt)}</span>`);
  }

  const pageCounterHtml = showPageNumbers
    ? isPagedJs
      ? `<span class="ftr-pages"><span class="page-counter"></span></span>`
      : `<span class="ftr-pages">${escapeHtml(language === 'ar' ? 'صفحة' : 'Page')} 1 / 1</span>`
    : '';

  const footerText =
    language === 'ar'
      ? settings.printFooterTextAr || settings.printFooterText
      : settings.printFooterText || settings.printFooterTextAr;

  return `
    <div class="running-footer">
      <div class="ftr-row">
        <div class="ftr-left">
          ${footerText ? `<span class="ftr-custom">${escapeHtml(footerText)}</span>` : ''}
          ${metaParts.length ? `<span class="ftr-meta">${metaParts.join(' <span class="sep">|</span> ')}</span>` : ''}
        </div>
        <div class="ftr-right">
          ${pageCounterHtml}
        </div>
      </div>
    </div>
  `;
}

function buildBodyContent(doc: PrintDocumentModel, ctx: PrintRenderContext): string {
  const { language } = ctx;
  const emptyLabel = language === 'ar' ? 'لا توجد بيانات' : 'No data available';

  const metaHtml = doc.meta?.length
    ? `
      <div class="meta-grid">
        ${doc.meta
          .map(
            (m) => `
          <div class="meta-item">
            <span class="meta-label">${escapeHtml(m.label)}</span>
            <span class="meta-value">${escapeHtml(m.value || '—')}</span>
          </div>`,
          )
          .join('')}
      </div>
    `
    : '';

  const sectionsHtml = doc.sections
    .map((section) => {
      const tableBody =
        section.rows.length > 0
          ? section.rows
              .map(
                (row, idx) => `
              <tr class="${idx % 2 === 1 ? 'alt-row' : ''}">
                ${section.columns
                  .map(
                    (col) =>
                      `<td style="text-align:${alignToCss(col.align)}">${renderCellValue(col, row)}</td>`,
                  )
                  .join('')}
              </tr>`,
              )
              .join('')
          : `<tr><td colspan="${Math.max(section.columns.length, 1)}" class="empty-cell">${escapeHtml(section.emptyText || emptyLabel)}</td></tr>`;

      const totalsHtml = section.totals?.length
        ? `
          <div class="totals-wrap">
            <div class="totals-box">
              ${section.totals
                .map(
                  (t) => `
                <div class="total-row ${t.bold ? 'total-bold' : ''}">
                  <span>${escapeHtml(t.label)}</span>
                  <span>${escapeHtml(t.value)}</span>
                </div>`,
                )
                .join('')}
            </div>
          </div>
        `
        : '';

      return `
        <section class="doc-section">
          ${section.title ? `<h2 class="section-title">${escapeHtml(section.title)}</h2>` : ''}
          <table class="data-table">
            <thead>
              <tr>
                ${section.columns
                  .map(
                    (col) =>
                      `<th style="text-align:${alignToCss(col.align)}">${escapeHtml(col.label)}</th>`,
                  )
                  .join('')}
              </tr>
            </thead>
            <tbody>
              ${tableBody}
            </tbody>
          </table>
          ${totalsHtml}
        </section>
      `;
    })
    .join('');

  const notesHtml = doc.notes
    ? `
      <div class="notes-box">
        <div class="notes-title">${escapeHtml(language === 'ar' ? 'ملاحظات' : 'Notes')}</div>
        <div class="notes-body">${escapeHtml(doc.notes)}</div>
      </div>
    `
    : '';

  const signaturesHtml = doc.signatures?.length
    ? `
      <div class="signatures-grid" style="grid-template-columns: repeat(${doc.signatures.length}, minmax(0, 1fr));">
        ${doc.signatures
          .map(
            (label) => `
          <div class="sig-box">
            <div class="sig-line"></div>
            <div class="sig-label">${escapeHtml(label)}</div>
          </div>`,
          )
          .join('')}
      </div>
    `
    : '';

  return `
    <div class="doc-title-bar">
      <div>
        <h1 class="doc-title">${escapeHtml(doc.title)}</h1>
        ${doc.subtitle ? `<p class="doc-subtitle">${escapeHtml(doc.subtitle)}</p>` : ''}
      </div>
    </div>
    ${metaHtml}
    ${sectionsHtml}
    ${notesHtml}
    ${signaturesHtml}
  `;
}

export function buildPrintHtml(
  doc: PrintDocumentModel,
  ctx: PrintRenderContext,
  options: BuildPrintHtmlOptions = {},
): string {
  const isRtl = ctx.language === 'ar';
  const paperSize = doc.paperSize ?? ctx.settings.printPaperSize ?? 'A4';
  const orientation = (doc.orientation ?? ctx.settings.printOrientation ?? 'Portrait').toLowerCase();
  const usePagedJs = Boolean(options.usePagedJs && options.pagedScriptUrl && !options.previewMode);
  const previewMode = Boolean(options.previewMode);

  const pageLabel = isRtl ? 'صفحة' : 'Page';
  const ofLabel = isRtl ? 'من' : 'of';

  const hasHeaderContent =
    (ctx.settings.printShowLogo && Boolean(ctx.settings.logoURL)) ||
    (ctx.settings.printShowLabName && Boolean(ctx.settings.labName || ctx.settings.labNameAr)) ||
    (ctx.settings.printShowAddress && Boolean(
      ctx.settings.address || ctx.settings.city || ctx.settings.country ||
      ctx.settings.addressAr || ctx.settings.cityAr || ctx.settings.countryAr,
    )) ||
    (ctx.settings.printShowPhone && Boolean(ctx.settings.phone)) ||
    (ctx.settings.printShowEmail && Boolean(ctx.settings.email)) ||
    Boolean(ctx.settings.printHeaderText || ctx.settings.printHeaderTextAr) ||
    ctx.settings.printShowDate;

  const topMargin = hasHeaderContent ? '30mm' : '14mm';
  const bottomMargin = '20mm';

  const pagedCss = usePagedJs
    ? `
    @page {
      size: ${paperSize} ${orientation};
      margin: ${topMargin} 12mm ${bottomMargin} 12mm;
      @top-center {
        content: element(running-header);
        width: 100%;
        vertical-align: bottom;
      }
      @bottom-center {
        content: element(running-footer);
        width: 100%;
        vertical-align: top;
      }
    }
    .running-header {
      position: running(running-header);
      width: 100%;
    }
    .running-footer {
      position: running(running-footer);
      width: 100%;
    }
    .page-counter::after {
      content: "${pageLabel} " counter(page) " ${ofLabel} " counter(pages);
    }
    `
    : previewMode
      ? `
    @page {
      size: ${paperSize} ${orientation};
      margin: 12mm;
    }
    body {
      background: #f1f5f9;
      padding: 12px;
    }
    .preview-sheet {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      padding: 16px 20px;
      box-shadow: 0 2px 8px rgba(15, 23, 42, 0.08);
      min-height: 240px;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      gap: 14px;
    }
    `
      : `
    @page {
      size: ${paperSize} ${orientation};
      margin: 12mm;
    }
    .fallback-shell {
      width: 100%;
      border-collapse: collapse;
    }
    .fallback-shell > thead { display: table-header-group; }
    .fallback-shell > tfoot { display: table-footer-group; }
    .fallback-shell > thead th,
    .fallback-shell > tfoot td,
    .fallback-shell > tbody > tr > td {
      border: none;
      padding: 0;
      font-weight: inherit;
      text-align: inherit;
      background: transparent;
    }
    .fallback-shell > thead .running-header { margin-bottom: 10px; }
    .fallback-shell > tfoot .running-footer { margin-top: 10px; }
    `;

  const headerHtml = buildHeaderBlock(ctx);
  const footerHtml = buildFooterBlock(ctx, doc, usePagedJs);
  const bodyContent = buildBodyContent(doc, ctx);

  let wrappedBody = '';
  if (usePagedJs) {
    wrappedBody = `
      ${headerHtml}
      ${footerHtml}
      <main class="doc-main">${bodyContent}</main>
    `;
  } else if (previewMode) {
    wrappedBody = `
      <div class="preview-sheet">
        <div>
          ${headerHtml}
          <div style="margin-top: 12px">${bodyContent}</div>
        </div>
        ${footerHtml}
      </div>
    `;
  } else {
    wrappedBody = `
      <table class="fallback-shell">
        <thead><tr><th>${headerHtml}</th></tr></thead>
        <tfoot><tr><td>${footerHtml}</td></tr></tfoot>
        <tbody><tr><td>${bodyContent}</td></tr></tbody>
      </table>
    `;
  }

  const pagedBootstrap = usePagedJs
    ? `
    <script>
      window.PagedConfig = {
        auto: true,
        after: function() {
          window.__pagedRendered = true;
          if (typeof window.__onPagedReady === 'function') {
            window.__onPagedReady();
          }
        }
      };
    </script>
    <script src="${escapeHtml(options.pagedScriptUrl || '')}" onerror="window.__pagedFailed=true; if (typeof window.__onPagedError === 'function') window.__onPagedError();"></script>
    `
    : '';

  return `<!DOCTYPE html>
<html lang="${isRtl ? 'ar' : 'en'}" dir="${isRtl ? 'rtl' : 'ltr'}">
<head>
  <meta charset="utf-8" />
  <title>${escapeHtml(doc.title)}</title>
  <style>
    ${options.fontCss || ''}

    * { box-sizing: border-box; }
    html, body {
      margin: 0;
      padding: 0;
      color: #0f172a;
      font-family: 'Cairo', 'Segoe UI', Tahoma, Arial, sans-serif;
      font-size: 11.5px;
      line-height: 1.45;
      -webkit-print-color-adjust: exact;
      print-color-adjust: exact;
    }

    /* Chromium computes RTL table boxes incorrectly during paginated layout
       (the table becomes unsplittable). Keep the page flow LTR and restore
       RTL direction on the blocks that render text. */
    html[dir="rtl"] body { direction: ltr; }
    html[dir="rtl"] .running-header,
    html[dir="rtl"] .running-footer,
    html[dir="rtl"] .doc-title-bar,
    html[dir="rtl"] .meta-grid,
    html[dir="rtl"] .data-table,
    html[dir="rtl"] .totals-box,
    html[dir="rtl"] .notes-box,
    html[dir="rtl"] .signatures-grid { direction: rtl; }

    ${pagedCss}

    .running-header {
      border-bottom: 2px solid #1e3a8a;
      padding-bottom: 8px;
    }
    .running-header-empty {
      border-bottom: none;
      padding-bottom: 0;
    }
    .hdr-row {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr);
      align-items: center;
      gap: 14px;
      direction: ltr;
    }
    .hdr-col {
      min-width: 0;
      line-height: 1.35;
    }
    .hdr-en {
      text-align: left;
    }
    .hdr-ar {
      text-align: right;
    }
    .hdr-center {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 3px;
      text-align: center;
      flex-shrink: 0;
    }
    .hdr-logo {
      max-height: 56px;
      max-width: 120px;
      object-fit: contain;
    }
    .hdr-lab-name {
      font-size: 15px;
      font-weight: 700;
      color: #1e3a8a;
    }
    .hdr-contact {
      font-size: 10px;
      color: #475569;
      margin-top: 2px;
    }
    .hdr-custom {
      font-size: 10.5px;
      color: #1e293b;
      margin-top: 2px;
      font-weight: 500;
    }
    .hdr-date {
      font-size: 9px;
      color: #64748b;
      white-space: nowrap;
    }
    .sep {
      margin: 0 4px;
      color: #94a3b8;
    }

    .running-footer {
      border-top: 1px solid #cbd5e1;
      padding-top: 6px;
      font-size: 9.5px;
      color: #475569;
    }
    .ftr-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
    }
    .ftr-left {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }
    .ftr-custom {
      color: #1e293b;
      font-weight: 500;
    }
    .ftr-right {
      flex-shrink: 0;
      font-weight: 600;
      color: #1e3a8a;
    }

    .doc-title-bar {
      margin-bottom: 12px;
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
    }
    .doc-title {
      margin: 0;
      font-size: 17px;
      font-weight: 700;
      color: #0f172a;
    }
    .doc-subtitle {
      margin: 2px 0 0;
      font-size: 11px;
      color: #475569;
    }

    .meta-grid {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 8px 12px;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 8px 10px;
      margin-bottom: 12px;
      break-inside: avoid;
      page-break-inside: avoid;
    }
    .meta-item {
      display: flex;
      flex-direction: column;
      gap: 1px;
    }
    .meta-label {
      font-size: 9.5px;
      color: #64748b;
    }
    .meta-value {
      font-size: 11px;
      font-weight: 600;
      color: #0f172a;
    }

    .doc-section {
      margin-bottom: 14px;
    }
    .section-title {
      margin: 0 0 6px;
      font-size: 13px;
      font-weight: 700;
      color: #1e3a8a;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 10.5px;
    }
    .data-table thead {
      display: table-header-group;
    }
    .data-table th {
      background: #1e3a8a;
      color: #ffffff;
      font-weight: 600;
      padding: 6px 8px;
      border: 1px solid #1e3a8a;
      white-space: nowrap;
    }
    .data-table td {
      padding: 5.5px 8px;
      border: 1px solid #cbd5e1;
      vertical-align: top;
      word-break: break-word;
    }
    .data-table tr {
      break-inside: avoid;
      page-break-inside: avoid;
    }
    .data-table tr.alt-row td {
      background: #f8fafc;
    }
    .empty-cell {
      text-align: center;
      color: #64748b;
      padding: 16px;
    }

    .totals-wrap {
      display: flex;
      justify-content: flex-end;
      margin-top: 8px;
      break-inside: avoid;
      page-break-inside: avoid;
    }
    .totals-box {
      min-width: 220px;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      padding: 8px 10px;
      background: #f8fafc;
    }
    .total-row {
      display: flex;
      justify-content: space-between;
      gap: 16px;
      padding: 2px 0;
      font-size: 11px;
    }
    .total-bold {
      border-top: 1px solid #94a3b8;
      margin-top: 4px;
      padding-top: 5px;
      font-weight: 700;
      font-size: 12px;
      color: #1e3a8a;
    }

    .notes-box {
      margin-top: 10px;
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 8px 10px;
      background: #fffbeb;
      break-inside: avoid;
      page-break-inside: avoid;
    }
    .notes-title {
      font-size: 10px;
      font-weight: 700;
      color: #92400e;
      margin-bottom: 2px;
    }
    .notes-body {
      font-size: 10.5px;
      white-space: pre-wrap;
    }

    .signatures-grid {
      display: grid;
      gap: 24px;
      margin-top: 26px;
      break-inside: avoid;
      page-break-inside: avoid;
    }
    .sig-box {
      text-align: center;
    }
    .sig-line {
      border-bottom: 1px solid #475569;
      height: 28px;
      margin-bottom: 4px;
    }
    .sig-label {
      font-size: 10px;
      color: #334155;
      font-weight: 600;
    }
  </style>
</head>
<body>
  ${wrappedBody}
  ${pagedBootstrap}
</body>
</html>`;
}
