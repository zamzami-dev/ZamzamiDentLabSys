import { printDocument } from './printDocument';
import type { PrintDocumentModel, PrintRenderContext } from './types';

/**
 * Exports as PDF using the native browser print dialog ("Save as PDF"),
 * preserving full Arabic shaping, RTL layout, and repeating headers/footers.
 */
export async function exportPdf(
  docModel: PrintDocumentModel,
  ctx: PrintRenderContext,
): Promise<void> {
  await printDocument(docModel, ctx);
}
