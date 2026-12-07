import type { InvoiceDto, VoucherDto } from '@/api/types';
import type { PrintColumn, PrintDocumentModel } from './types';
import { formatMoney } from './utils';

export function buildInvoicePrintModel(
  invoice: InvoiceDto,
  language = 'ar',
): PrintDocumentModel {
  const isRtl = language === 'ar';

  const columns: PrintColumn[] = [
    { key: 'lineNo', label: '#', align: 'center' },
    { key: 'description', label: isRtl ? 'الوصف / البيان' : 'Description' },
    { key: 'quantity', label: isRtl ? 'الكمية' : 'Qty', align: 'center' },
    {
      key: 'unitPrice',
      label: isRtl ? 'سعر الوحدة' : 'Unit Price',
      align: 'end',
      format: (val) => formatMoney(val, language),
    },
    {
      key: 'discountPct',
      label: isRtl ? 'الخصم %' : 'Discount %',
      align: 'center',
      format: (val) => (val ? `${val}%` : '0%'),
    },
    {
      key: 'lineTotal',
      label: isRtl ? 'الإجمالي' : 'Total',
      align: 'end',
      format: (val) => formatMoney(val, language),
    },
  ];

  const rows = (invoice.lines || []).map((line, idx) => ({
    lineNo: idx + 1,
    description: line.description,
    quantity: line.quantity,
    unitPrice: line.unitPrice,
    discountPct: line.discountPct,
    lineTotal: line.lineTotal,
  }));

  const meta = [
    { label: isRtl ? 'رقم الفاتورة' : 'Invoice #', value: invoice.invoiceNumber },
    { label: isRtl ? 'تاريخ الفاتورة' : 'Invoice Date', value: invoice.invoiceDate ? invoice.invoiceDate.slice(0, 10) : '' },
    { label: isRtl ? 'تاريخ الاستحقاق' : 'Due Date', value: invoice.dueDate ? invoice.dueDate.slice(0, 10) : '' },
    { label: isRtl ? 'العيادة' : 'Clinic', value: invoice.clinicName },
  ];

  if (invoice.clinicContactPerson) {
    meta.push({ label: isRtl ? 'الطبيب / جهة الاتصال' : 'Contact Person', value: invoice.clinicContactPerson });
  }
  if (invoice.clinicPhone) {
    meta.push({ label: isRtl ? 'هاتف العيادة' : 'Clinic Phone', value: invoice.clinicPhone });
  }
  if (invoice.clinicTaxNumber) {
    meta.push({ label: isRtl ? 'الرقم الضريبي للعيادة' : 'Clinic Tax #', value: invoice.clinicTaxNumber });
  }
  if (invoice.clinicAddress) {
    meta.push({ label: isRtl ? 'عنوان العيادة' : 'Clinic Address', value: invoice.clinicAddress });
  }

  const totals = [
    { label: isRtl ? 'المجموع الفرعي' : 'Subtotal', value: formatMoney(invoice.subTotal, language) },
    { label: isRtl ? 'الخصم' : 'Discount', value: formatMoney(invoice.discountAmount, language) },
    { label: isRtl ? 'الضريبة' : 'Tax', value: formatMoney(invoice.taxAmount, language) },
    { label: isRtl ? 'إجمالي الفاتورة' : 'Total Amount', value: formatMoney(invoice.totalAmount, language), bold: true },
    { label: isRtl ? 'المدفوع' : 'Amount Paid', value: formatMoney(invoice.amountPaid, language) },
    { label: isRtl ? 'المتبقي' : 'Balance Due', value: formatMoney(invoice.balance, language), bold: true },
  ];

  return {
    title: isRtl ? 'فاتورة مبيعات' : 'Sales Invoice',
    subtitle: `${isRtl ? 'رقم' : 'No.'} ${invoice.invoiceNumber}`,
    meta,
    sections: [
      {
        columns,
        rows,
        totals,
      },
    ],
    notes: invoice.notes || undefined,
    signatures: [
      isRtl ? 'توقيع المحاسب' : 'Accountant Signature',
      isRtl ? 'توقيع المستلم' : 'Recipient Signature',
    ],
    fileName: `Invoice-${invoice.invoiceNumber}`,
  };
}

export function buildVoucherPrintModel(
  voucher: VoucherDto,
  language = 'ar',
): PrintDocumentModel {
  const isRtl = language === 'ar';
  const isReceipt = voucher.type === 'Receipt' || voucher.type === 'قبض';

  const typeLabel = isReceipt
    ? (isRtl ? 'سند قبض' : 'Receipt Voucher')
    : (isRtl ? 'سند صرف' : 'Payment Voucher');

  const meta = [
    { label: isRtl ? 'رقم السند' : 'Voucher #', value: voucher.voucherNumber },
    { label: isRtl ? 'نوع السند' : 'Type', value: typeLabel },
    { label: isRtl ? 'التاريخ' : 'Date', value: voucher.voucherDate ? voucher.voucherDate.slice(0, 10) : '' },
    { label: isRtl ? 'الطرف / المستفيد' : 'Party / Recipient', value: voucher.partyName || '—' },
    { label: isRtl ? 'الحساب الخزني' : 'Cash Account', value: voucher.cashAccountName || '—' },
    { label: isRtl ? 'المبلغ' : 'Amount', value: formatMoney(voucher.amount, language) },
    { label: isRtl ? 'المرجع' : 'Reference', value: voucher.reference || '—' },
    { label: isRtl ? 'الحالة' : 'Status', value: voucher.status || '—' },
  ];

  const columns: PrintColumn[] = [
    { key: 'field', label: isRtl ? 'البيان' : 'Field' },
    { key: 'details', label: isRtl ? 'التفاصيل' : 'Details' },
  ];

  const rows = [
    { field: isRtl ? 'وصف العملية' : 'Description', details: voucher.description || '—' },
    { field: isRtl ? 'ملاحظات' : 'Notes', details: voucher.notes || '—' },
  ];

  return {
    title: typeLabel,
    subtitle: `${isRtl ? 'رقم' : 'No.'} ${voucher.voucherNumber}`,
    meta,
    sections: [
      {
        columns,
        rows,
        totals: [
          {
            label: isRtl ? 'إجمالي المبلغ' : 'Total Amount',
            value: formatMoney(voucher.amount, language),
            bold: true,
          },
        ],
      },
    ],
    signatures: [
      isRtl ? 'توقيع المحاسب' : 'Accountant Signature',
      isRtl ? 'توقيع المستلم / الطرف' : 'Recipient Signature',
    ],
    fileName: `Voucher-${voucher.voucherNumber}`,
  };
}
