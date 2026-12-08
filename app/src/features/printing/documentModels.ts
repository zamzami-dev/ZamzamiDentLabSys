import type { InvoiceDto, TechnicianStatementDto, VoucherDto } from '@/api/types';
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

export function buildTechnicianStatementPrintModel(
  statement: TechnicianStatementDto,
  language = 'ar',
): PrintDocumentModel {
  const isRtl = language === 'ar';

  const wageTypeLabel = (value: string) => {
    const labels: Record<string, string> = {
      Percentage: isRtl ? 'نسبة مئوية' : 'Percentage',
      FixedAmount: isRtl ? 'مبلغ ثابت' : 'Fixed Amount',
    };
    return labels[value] ?? value;
  };

  const statusLabel = (value: string) => {
    const labels: Record<string, string> = {
      Pending: isRtl ? 'معلّق' : 'Pending',
      Accrued: isRtl ? 'مستحق' : 'Accrued',
      Reversed: isRtl ? 'ملغى' : 'Reversed',
    };
    return labels[value] ?? value;
  };

  const columns: PrintColumn[] = [
    { key: 'lineNo', label: '#', align: 'center' },
    { key: 'date', label: isRtl ? 'التاريخ' : 'Date', align: 'center' },
    { key: 'caseNumber', label: isRtl ? 'رقم الحالة' : 'Case #' },
    { key: 'stageName', label: isRtl ? 'المرحلة' : 'Stage' },
    { key: 'productName', label: isRtl ? 'المنتج' : 'Product' },
    { key: 'wageType', label: isRtl ? 'طريقة الأجر' : 'Wage Type', align: 'center' },
    {
      key: 'finalAmount',
      label: isRtl ? 'المبلغ' : 'Amount',
      align: 'end',
      format: (val) => formatMoney(val, language),
    },
    { key: 'status', label: isRtl ? 'حالة الأجر' : 'Wage Status', align: 'center' },
  ];

  const rows = (statement.lines || []).map((line, idx) => ({
    lineNo: idx + 1,
    date: line.createdAt ? line.createdAt.slice(0, 10) : '',
    caseNumber: line.caseNumber || '—',
    stageName: line.stageName || '—',
    productName: line.productName || '—',
    wageType: wageTypeLabel(line.wageType),
    finalAmount: line.finalAmount,
    status: statusLabel(line.accrualStatus),
  }));

  const period =
    statement.from || statement.to
      ? `${statement.from ? statement.from.slice(0, 10) : '…'} — ${statement.to ? statement.to.slice(0, 10) : '…'}`
      : (isRtl ? 'كل الفترات' : 'All periods');

  const meta = [
    { label: isRtl ? 'الفني' : 'Technician', value: statement.technicianName },
    { label: isRtl ? 'التخصص' : 'Specialty', value: statement.specialization || '—' },
    { label: isRtl ? 'الفترة' : 'Period', value: period },
    { label: isRtl ? 'عدد البنود' : 'Line Count', value: String(statement.lineCount) },
  ];

  const totals = [
    {
      label: isRtl ? 'أجور النسب' : 'Percentage Wages',
      value: formatMoney(statement.percentageAmount, language),
    },
    {
      label: isRtl ? 'الأجور الثابتة' : 'Fixed Wages',
      value: formatMoney(statement.fixedAmount, language),
    },
    {
      label: isRtl ? 'المعلّق' : 'Pending',
      value: formatMoney(statement.pendingAmount, language),
    },
    {
      label: isRtl ? 'المستحق' : 'Accrued',
      value: formatMoney(statement.accruedAmount, language),
    },
    {
      label: isRtl ? 'الرصيد الإجمالي' : 'Total Balance',
      value: formatMoney(statement.totalAmount, language),
      bold: true,
    },
  ];

  if (statement.reversedAmount > 0) {
    totals.push({
      label: isRtl ? 'ملغى (لا يدخل الرصيد)' : 'Reversed (excluded)',
      value: formatMoney(statement.reversedAmount, language),
    });
  }

  return {
    title: isRtl ? 'كشف حساب فني' : 'Technician Statement',
    subtitle: statement.technicianName,
    meta,
    sections: [
      {
        columns,
        rows,
        totals,
        emptyText: isRtl ? 'لا توجد حركات في هذه الفترة' : 'No transactions in this period',
      },
    ],
    signatures: [
      isRtl ? 'توقيع الفني' : 'Technician Signature',
      isRtl ? 'توقيع المحاسب' : 'Accountant Signature',
    ],
    fileName: `Technician-Statement-${statement.technicianID}`,
  };
}
