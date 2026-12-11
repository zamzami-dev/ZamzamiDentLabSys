import type {
  Case,
  CaseStep,
  Clinic,
  Dentist,
  Invoice,
  InvoiceItem,
  Material,
  MonthlyData,
  Patient,
  Payment,
  Product,
  StatusBreakdown,
  Technician,
  WorkStage,
} from '@/types';
import type {
  CaseDto,
  CaseListDto,
  CaseStepDto,
  ClinicDto,
  DashboardReportDto,
  DentistDto,
  InvoiceDto,
  InvoiceListDto,
  MaterialDto,
  PatientDto,
  PaymentListDto,
  ProductDto,
  RevenueReportDto,
  TechnicianDto,
  WorkStageDto,
} from './types';

/** yyyy-MM-dd (or empty) for display in the existing UI tables. */
export function formatDate(value?: string | null): string {
  return value ? value.slice(0, 10) : '';
}

/** Pick the Arabic value when the UI is in Arabic and a translation exists. */
export function localizedText(
  language: string | undefined,
  primary: string | null | undefined,
  arabic: string | null | undefined,
): string {
  const isArabic = (language || '').toLowerCase().startsWith('ar');
  if (isArabic && arabic) return arabic;
  return primary ?? '';
}

const CASE_STATUS_MAP: Record<string, Case['status']> = {
  Received: 'received',
  InProgress: 'inProgress',
  QC: 'qc',
  Ready: 'completed',
  Delivered: 'delivered',
  Cancelled: 'cancelled',
  Rework: 'onHold',
};

const STEP_STATUS_MAP: Record<string, CaseStep['status']> = {
  Done: 'completed',
  InProgress: 'in_progress',
  Pending: 'pending',
  Skipped: 'skipped',
};

const INVOICE_STATUS_MAP: Record<string, Invoice['status']> = {
  Draft: 'draft',
  Sent: 'sent',
  PartiallyPaid: 'partial',
  Paid: 'paid',
  Overdue: 'overdue',
  Cancelled: 'cancelled',
};

const PAYMENT_METHOD_MAP: Record<string, Payment['method']> = {
  Cash: 'cash',
  Cheque: 'check',
  BankTransfer: 'bank',
  CreditCard: 'card',
  Online: 'other',
  Other: 'other',
};

const MATERIAL_STATUS_MAP: Record<string, Material['status']> = {
  OK: 'in_stock',
  LowStock: 'low_stock',
  OutOfStock: 'out_of_stock',
};

const CATEGORY_MAP: Record<string, string> = {
  Crowns: 'crown',
  Bridges: 'crown',
  Dentures: 'denture',
  Implants: 'implant',
  Orthodontics: 'orthodontic',
};

const STATUS_COLORS: Record<string, string> = {
  received: '#3b82f6',
  inProgress: '#f59e0b',
  onHold: '#ef4444',
  qc: '#8b5cf6',
  completed: '#10b981',
  delivered: '#06b6d4',
  cancelled: '#6b7280',
};

function mapCaseStatus(status: string): Case['status'] {
  return CASE_STATUS_MAP[status] ?? 'received';
}

function mapPriority(priority: string): Case['priority'] {
  const value = priority.toLowerCase();
  return value === 'low' || value === 'high' || value === 'urgent' ? value : 'normal';
}

// ---- Numeric enum values for command payloads (System.Text.Json binds enums by number) ----

export const PRIORITY_NUM: Record<Case['priority'], number> = { low: 1, normal: 2, high: 3, urgent: 4 };
export const CASE_STATUS_NUM: Record<Case['status'], number> = {
  received: 1,
  inProgress: 2,
  onHold: 7,
  qc: 3,
  completed: 4,
  delivered: 5,
  cancelled: 6,
};
export const PAYMENT_METHOD_NUM: Record<Payment['method'], number> = {
  cash: 1,
  check: 3,
  bank: 2,
  card: 4,
  other: 6,
};
export const GENDER_NUM: Record<Patient['gender'], number> = { male: 1, female: 2, other: 3 };
export const MATERIAL_TYPE_NUM: Record<string, number> = {
  Metal: 1,
  Ceramic: 2,
  Resin: 3,
  Zirconia: 4,
  Wax: 5,
  Impression: 6,
  Consumable: 7,
  Other: 8,
};
export const MOVEMENT_TYPE_NUM: Record<string, number> = {
  IN: 1,
  OUT: 2,
  RETURN: 3,
  SCRAP: 4,
  ADJUST: 5,
};
export const PAYMENT_TERMS_NUM: Record<string, number> = {
  Immediate: 1,
  Net15: 2,
  Net30: 3,
  Net60: 4,
  Monthly: 5,
};

// ---- DTO -> UI model mappers ----

export function mapCaseListItem(dto: CaseListDto): Case {
  return {
    id: dto.caseID,
    caseNumber: dto.caseNumber,
    patientName: dto.patientName ?? '',
    patientNameAr: dto.patientNameAr ?? '',
    dentistName: dto.dentistName,
    dentistNameAr: dto.dentistNameAr ?? '',
    clinicName: dto.clinicName,
    clinicNameAr: dto.clinicNameAr ?? '',
    product: dto.productName ?? '',
    productNameAr: dto.productNameAr ?? '',
    material: '',
    status: mapCaseStatus(dto.status),
    priority: mapPriority(dto.priority),
    dueDate: formatDate(dto.dueDate),
    receivedDate: formatDate(dto.receivedDate),
    trialDate: formatDate(dto.trialDate),
    deliveredDate: formatDate(dto.deliveredDate),
    teeth: '',
    shade: '',
    notes: '',
    steps: [],
    items: [],
  };
}

export function mapCase(dto: CaseDto): Case {
  return {
    id: dto.caseID,
    caseNumber: dto.caseNumber,
    clinicId: dto.clinicID,
    dentistId: dto.dentistID,
    patientId: dto.patientID ?? null,
    patientNameFree: dto.patientNameFree ?? '',
    caseTypeId: dto.caseTypeID ?? null,
    technicianWageCap: dto.technicianWageCap ?? null,
    specialInstructions: dto.specialInstructions ?? '',
    impressionType: dto.impressionType ?? '',
    patientName: dto.patientName ?? '',
    patientNameAr: dto.patientNameAr ?? '',
    dentistName: dto.dentistName,
    dentistNameAr: dto.dentistNameAr ?? '',
    clinicName: dto.clinicName,
    clinicNameAr: dto.clinicNameAr ?? '',
    product: dto.items.map((i) => i.productName).filter(Boolean).join(' + '),
    productNameAr: dto.items.map((i) => i.productNameAr).filter(Boolean).join(' + '),
    material: '',
    status: mapCaseStatus(dto.status),
    priority: mapPriority(dto.priority),
    dueDate: formatDate(dto.dueDate),
    receivedDate: formatDate(dto.receivedDate),
    trialDate: formatDate(dto.trialDate),
    deliveredDate: formatDate(dto.deliveredDate),
    teeth: dto.items.map((i) => i.toothNumbers).filter(Boolean).join(' / '),
    shade: dto.items.map((i) => i.shadeCode).filter(Boolean).join(', '),
    notes: dto.clinicalNotes ?? '',
    trialRequired: dto.trialRequired,
    trialStatus: dto.trialStatus,
    currentTrialRound: dto.currentTrialRound,
    steps: dto.steps.map(mapCaseStep),
    items: dto.items.map((item) => ({
      id: item.itemID,
      productID: item.productID,
      productName: item.productName,
      toothNumbers: item.toothNumbers,
      quantity: item.quantity,
      shadeID: item.shadeID ?? null,
      shadeNote: item.shadeNote ?? '',
      unitPrice: item.unitPrice,
      notes: item.notes ?? '',
    })),
  };
}

function mapCaseStep(dto: CaseStepDto): CaseStep {
  return {
    id: dto.stepID,
    itemID: dto.itemID ?? null,
    stageTypeID: dto.stageTypeID,
    productName: dto.productName ?? null,
    name: dto.stageName,
    sortOrder: dto.sortOrder,
    status: STEP_STATUS_MAP[dto.status] ?? 'pending',
    phase: dto.phase,
    technicianID: dto.technicianID ?? null,
    technician: dto.technicianName ?? '',
    assignedAt: formatDate(dto.assignedAt),
    assignedByName: dto.assignedByName ?? '',
    dueAt: formatDate(dto.dueAt),
    attemptNumber: dto.attemptNumber,
    startedAt: formatDate(dto.startedAt),
    completedAt: formatDate(dto.completedAt),
    isQcStage: dto.isQCStage,
    qcPassed: dto.qcPassed ?? null,
    remarks: dto.remarks ?? '',
  };
}

export function mapClinic(dto: ClinicDto): Clinic {
  return {
    id: dto.clinicID,
    name: dto.clinicName,
    nameAr: dto.clinicNameAr ?? '',
    contactPerson: dto.contactPerson ?? '',
    phone: dto.phone ?? '',
    email: dto.email ?? '',
    address: dto.address ?? '',
    city: '',
    taxNumber: dto.taxNumber ?? '',
    paymentTerms: dto.paymentTerms || 'Net30',
    creditLimit: dto.creditLimit,
    status: dto.isActive ? 'active' : 'inactive',
    casesCount: dto.caseCount,
  };
}

export function mapDentist(dto: DentistDto): Dentist {
  return {
    id: dto.dentistID,
    name: dto.fullName || `${dto.firstName} ${dto.lastName}`.trim(),
    nameAr: dto.fullNameAr || `${dto.firstNameAr ?? ''} ${dto.lastNameAr ?? ''}`.trim(),
    specialty: dto.specialty ?? '',
    phone: dto.phone ?? '',
    email: dto.email ?? '',
    licenseNumber: dto.licenseNumber ?? '',
    isActive: dto.isActive,
    clinicId: dto.clinicID ?? 0,
    clinicName: dto.clinicName ?? '',
    casesCount: dto.caseCount,
  };
}

function ageFromDob(dob?: string | null): number {
  if (!dob) return 0;
  const birth = new Date(dob);
  if (Number.isNaN(birth.getTime())) return 0;
  const today = new Date();
  let age = today.getFullYear() - birth.getFullYear();
  const monthDiff = today.getMonth() - birth.getMonth();
  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birth.getDate())) age -= 1;
  return Math.max(0, age);
}

export function mapPatient(dto: PatientDto): Patient {
  const gender = dto.gender?.toUpperCase();
  return {
    id: dto.patientID,
    name: dto.fullName || `${dto.firstName} ${dto.lastName}`.trim(),
    nameAr: dto.fullNameAr || `${dto.firstNameAr ?? ''} ${dto.lastNameAr ?? ''}`.trim(),
    phone: dto.phone ?? '',
    email: '',
    gender: gender === 'F' ? 'female' : gender === 'M' ? 'male' : 'other',
    dateOfBirth: formatDate(dto.dateOfBirth),
    age: ageFromDob(dto.dateOfBirth),
    address: '',
    notes: dto.notes ?? '',
    clinicId: dto.clinicID ?? 0,
    dentistId: 0,
    dentistName: dto.clinicName ?? '',
    casesCount: dto.caseCount,
  };
}

export function mapProduct(dto: ProductDto): Product {
  return {
    id: dto.productID,
    productCode: dto.productCode,
    name: dto.productName,
    nameAr: dto.productNameAr ?? '',
    category: CATEGORY_MAP[dto.categoryName ?? ''] ?? 'other',
    categoryId: dto.categoryID ?? null,
    categoryName: dto.categoryName ?? '',
    categoryNameAr: dto.categoryNameAr ?? '',
    unitId: dto.unitID ?? null,
    unitName: dto.unitName ?? '',
    description: dto.material ?? '',
    basePrice: dto.basePrice,
    turnaroundDays: dto.turnaroundDays,
    requiresShade: dto.requiresShade,
    status: dto.isActive ? 'active' : 'inactive',
    materialCost: dto.materialCost ?? 0,
  };
}

export function mapMaterial(dto: MaterialDto): Material {
  return {
    id: dto.materialID,
    name: dto.materialName,
    nameAr: dto.materialNameAr ?? '',
    type: dto.materialType,
    supplier: dto.supplierName ?? '',
    supplierId: dto.supplierID ?? null,
    unitId: dto.unitID ?? null,
    unit: dto.unitName || dto.unit,
    unitPrice: dto.unitCost,
    stockQuantity: dto.qtyOnHand,
    minStock: dto.minStockLevel,
    reorderQty: dto.reorderQty,
    isActive: dto.isActive,
    status: MATERIAL_STATUS_MAP[dto.stockStatus] ?? 'in_stock',
  };
}

export function mapInvoice(dto: InvoiceDto): Invoice {
  const lines: InvoiceItem[] = dto.lines.map((line) => ({
    id: line.lineID,
    caseNumber: '',
    description: line.description,
    quantity: line.quantity,
    unitPrice: line.unitPrice,
    total: line.lineTotal,
  }));

  return {
    id: dto.invoiceID,
    invoiceNumber: dto.invoiceNumber,
    clinicId: 0,
    clinicName: dto.clinicName,
    date: formatDate(dto.invoiceDate),
    dueDate: formatDate(dto.dueDate),
    subtotal: dto.subTotal,
    tax: dto.taxAmount,
    discount: dto.discountAmount,
    total: dto.totalAmount,
    paid: dto.amountPaid,
    balance: dto.balance,
    status: INVOICE_STATUS_MAP[dto.status] ?? 'draft',
    items: lines,
  };
}

export function mapInvoiceListItem(dto: InvoiceListDto): Invoice {
  return {
    id: dto.invoiceID,
    invoiceNumber: dto.invoiceNumber,
    clinicId: 0,
    clinicName: dto.clinicName,
    date: formatDate(dto.invoiceDate),
    dueDate: formatDate(dto.dueDate),
    subtotal: dto.totalAmount,
    tax: 0,
    discount: 0,
    total: dto.totalAmount,
    paid: dto.totalAmount - dto.balance,
    balance: dto.balance,
    status: INVOICE_STATUS_MAP[dto.status] ?? 'draft',
    items: [],
  };
}

export function mapPayment(dto: PaymentListDto): Payment {
  return {
    id: dto.paymentID,
    invoiceId: dto.invoiceID ?? 0,
    invoiceNumber: dto.invoiceNumber,
    clinicName: dto.clinicName,
    amount: dto.amount,
    method: PAYMENT_METHOD_MAP[dto.method] ?? 'other',
    date: formatDate(dto.paymentDate),
    reference: dto.reference ?? '',
    notes: dto.notes ?? '',
  };
}

export function mapTechnician(dto: TechnicianDto): Technician {
  return {
    id: dto.technicianID,
    name: dto.fullName || `${dto.firstName} ${dto.lastName}`.trim(),
    nameAr: dto.fullNameAr || `${dto.firstNameAr ?? ''} ${dto.lastNameAr ?? ''}`.trim(),
    specialty: dto.specialization ?? '',
    phone: dto.phone ?? '',
    email: dto.email ?? '',
    hourlyRate: dto.hourlyRate,
    monthlySalary: dto.monthlySalary ?? 0,
    dailyCapacity: dto.dailyCapacity ?? 8,
    hiredAt: formatDate(dto.hiredAt),
    status: dto.isActive ? 'active' : 'inactive',
    activeCases: dto.activeCases,
  };
}

// Work stages have no description/color columns in the API; derive them from
// the real stage metadata so the timeline keeps its existing look.
const STAGE_COLORS = ['#3b82f6', '#f59e0b', '#8b5cf6', '#ef4444', '#ec4899', '#10b981', '#06b6d4', '#6366f1'];

export function mapWorkStage(dto: WorkStageDto, index: number): WorkStage {
  const duration = dto.defaultDuration ?? 0;
  const description = dto.isQCStage
    ? 'Inspect and verify quality'
    : duration > 0
      ? `Estimated duration: ${duration} minutes`
      : '';
  return {
    id: dto.stageTypeID,
    name: dto.stageName,
    nameAr: dto.stageNameAr ?? '',
    description,
    order: dto.sortOrder,
    color: STAGE_COLORS[index % STAGE_COLORS.length],
    defaultDuration: duration,
    isQcStage: dto.isQCStage,
    phase: dto.phase,
  };
}

export function mapDashboardStats(dto: DashboardReportDto) {
  return {
    totalCases: dto.totalCases,
    activeCases: dto.inProgressCases,
    completedCases: dto.completedCases,
    overdueCases: dto.overdueCases,
    totalClinics: dto.totalClinics,
    totalDentists: dto.totalDentists,
    totalPatients: dto.totalPatients,
    revenue: dto.monthRevenue,
    pendingInvoices: dto.pendingInvoices,
    lowStock: dto.lowStockCount,
  };
}

export function mapStatusBreakdown(dto: DashboardReportDto): StatusBreakdown[] {
  return dto.statusBreakdown.map((item) => ({
    // Normalise to the camelCase key so the chart legend can reuse the same
    // translations as the case tables (`cases.statuses.*`).
    status: mapCaseStatus(item.status),
    count: item.count,
    color: STATUS_COLORS[mapCaseStatus(item.status)] ?? '#94a3b8',
  }));
}

const MONTH_LABELS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

export function mapMonthlyRevenue(report: RevenueReportDto[]): MonthlyData[] {
  return report.map((item) => {
    const [, month] = item.period.split('-');
    const monthIndex = Number(month) - 1;
    return {
      month: MONTH_LABELS[monthIndex] ?? item.period,
      monthIndex: monthIndex >= 0 && monthIndex < 12 ? monthIndex : undefined,
      cases: item.caseCount,
      revenue: item.revenue,
    };
  });
}

export interface ActivityItem {
  id: string;
  actionKey: string;
  actionParams: Record<string, string | number>;
  user: string;
  time: string;
  type: 'case' | 'invoice' | 'payment' | 'inventory' | 'clinic';
}

/** Derive the activity feed from real dashboard data (no endpoint exists for a log). */
export function mapRecentActivity(dto: DashboardReportDto): ActivityItem[] {
  const items: ActivityItem[] = dto.recentCases.map((item) => ({
    id: `case-${item.caseID}`,
    actionKey: 'dashboard.activity.case',
    actionParams: {
      number: item.caseNumber,
      status: item.status,
      statusKey: mapCaseStatus(item.status),
    },
    user: item.clinicName,
    time: formatDate(item.dueDate),
    type: 'case',
  }));

  dto.overdueInvoices.forEach((invoice) => {
    items.push({
      id: `invoice-${invoice.invoiceID}`,
      actionKey: 'dashboard.activity.invoiceOverdue',
      actionParams: { number: invoice.invoiceNumber },
      user: invoice.clinicName,
      time: formatDate(invoice.dueDate),
      type: 'invoice',
    });
  });

  dto.stockAlerts.forEach((alert) => {
    items.push({
      id: `stock-${alert.alertID}`,
      actionKey: 'dashboard.activity.stock',
      actionParams: { type: alert.alertType, material: alert.materialName },
      user: `${alert.currentQty} / ${alert.minLevel}`,
      time: formatDate(alert.createdAt),
      type: 'inventory',
    });
  });

  return items.slice(0, 8);
}
