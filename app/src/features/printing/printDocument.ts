import { buildPrintHtml, collectCairoFontCss } from './buildPrintHtml';
import type { PrintDocumentModel, PrintRenderContext } from './types';
import { safeFileName } from './utils';

function waitForImagesAndFonts(doc: Document): Promise<void> {
  const images = Array.from(doc.images).map((img) => {
    if (img.complete) return Promise.resolve();
    return new Promise<void>((resolve) => {
      const done = () => resolve();
      img.addEventListener('load', done, { once: true });
      img.addEventListener('error', done, { once: true });
      window.setTimeout(done, 2500);
    });
  });

  const fontsReady = doc.fonts?.ready
    ? Promise.race([
        doc.fonts.ready.then(() => undefined),
        new Promise<void>((resolve) => window.setTimeout(resolve, 1500)),
      ])
    : Promise.resolve();

  return Promise.all([...images, fontsReady]).then(() => undefined);
}

function renderInIframe(html: string): HTMLIFrameElement {
  const iframe = document.createElement('iframe');
  iframe.setAttribute('aria-hidden', 'true');
  iframe.style.position = 'fixed';
  iframe.style.right = '0';
  iframe.style.bottom = '0';
  iframe.style.width = '1px';
  iframe.style.height = '1px';
  iframe.style.border = '0';
  iframe.style.opacity = '0';
  iframe.style.pointerEvents = 'none';
  document.body.appendChild(iframe);

  const doc = iframe.contentDocument;
  if (doc) {
    doc.open();
    doc.write(html);
    doc.close();
  }
  return iframe;
}

function waitForPagedJs(iframe: HTMLIFrameElement, timeoutMs = 6000): Promise<boolean> {
  return new Promise<boolean>((resolve) => {
    const win = iframe.contentWindow as
      | (Window & {
          __pagedRendered?: boolean;
          __pagedFailed?: boolean;
          __onPagedReady?: () => void;
          __onPagedError?: () => void;
        })
      | null;

    if (!win) {
      resolve(false);
      return;
    }

    if (win.__pagedRendered) {
      resolve(true);
      return;
    }
    if (win.__pagedFailed) {
      resolve(false);
      return;
    }

    let settled = false;
    const finish = (ok: boolean) => {
      if (settled) return;
      settled = true;
      window.clearTimeout(timer);
      resolve(ok);
    };

    const timer = window.setTimeout(() => finish(false), timeoutMs);
    win.__onPagedReady = () => finish(true);
    win.__onPagedError = () => finish(false);
  });
}

function triggerIframePrint(iframe: HTMLIFrameElement, suggestedTitle?: string): void {
  const win = iframe.contentWindow;
  if (!win) {
    iframe.remove();
    return;
  }

  const prevTitle = document.title;
  if (suggestedTitle) {
    document.title = safeFileName(suggestedTitle, prevTitle);
  }

  let cleaned = false;
  const cleanup = () => {
    if (cleaned) return;
    cleaned = true;
    document.title = prevTitle;
    window.setTimeout(() => {
      iframe.remove();
    }, 300);
  };

  win.addEventListener('afterprint', cleanup, { once: true });
  window.setTimeout(cleanup, 60_000);

  win.focus();
  win.print();
}

export async function printDocument(
  docModel: PrintDocumentModel,
  ctx: PrintRenderContext,
): Promise<void> {
  const fontCss = collectCairoFontCss();
  const pagedScriptUrl = new URL('./vendor/paged.polyfill.min.js', window.location.href).href;

  const pagedHtml = buildPrintHtml(docModel, ctx, {
    usePagedJs: true,
    fontCss,
    pagedScriptUrl,
  });

  const iframe = renderInIframe(pagedHtml);
  const pagedOk = await waitForPagedJs(iframe);

  if (pagedOk && iframe.contentDocument) {
    await waitForImagesAndFonts(iframe.contentDocument);
    triggerIframePrint(iframe, docModel.fileName || docModel.title);
    return;
  }

  iframe.remove();

  // Fallback to native browser table header/footer repeating print
  const fallbackHtml = buildPrintHtml(docModel, ctx, {
    usePagedJs: false,
    fontCss,
  });
  const fallbackIframe = renderInIframe(fallbackHtml);
  await new Promise<void>((resolve) => window.setTimeout(resolve, 150));
  if (fallbackIframe.contentDocument) {
    await waitForImagesAndFonts(fallbackIframe.contentDocument);
  }
  triggerIframePrint(fallbackIframe, docModel.fileName || docModel.title);
}
