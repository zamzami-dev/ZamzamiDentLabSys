/** Backend (PascalCase) DTO shapes returned by the ASP.NET Core API. */

export interface PaginatedList<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalPages: number;
  totalCount: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export type AuditLogAction = 'INSERT' | 'UPDATE' | 'DELETE';

export interface AuditLogDto {
  logID: number;
  labID: number;
  tableName: string;
  recordID: number;
  action: AuditLogAction | string;
  changedByUserID?: number | null;
  changedByUserName?: string | null;
  changedAt: string;
  oldValues?: string | null;
  newValues?: string | null;
}

export interface AuditLogQuery {
  page?: number;
  pageSize?: number;
  tableName?: string;
  action?: AuditLogAction | '';
  changedByUserID?: number;
  recordID?: number;
  search?: string;
  from?: string;
  to?: string;
}

export interface LoginRequest {
  username: string;
  password: string;
  labId: number;
}

export interface UserDto {
  userID: number;
  username: string;
  fullName: string;
  email: string;
  roleId: number;
  roleName: string;
  labID: number;
  labName: string;
  linkedEntityID?: number | null;
  linkedEntityType?: string | null;
  permissions: string[];
}

export interface LoginResponse {
  token: string;
  refreshToken: string;
  expiresAt: string;
  user: UserDto;
}

export interface CaseListDto {
  caseID: number;
  caseNumber: string;
  clinicName: string;
  clinicNameAr?: string | null;
  dentistName: string;
  dentistNameAr?: string | null;
  patientName?: string | null;
  patientNameAr?: string | null;
  productName?: string | null;
  productNameAr?: string | null;
  status: string;
  priority: string;
  receivedDate: string;
  trialDate?: string | null;
  dueDate: string;
  deliveredDate?: string | null;
  itemCount: number;
  totalPrice: number;
}

export interface CaseItemDto {
  itemID: number;
  productID: number;
  productName: string;
  productNameAr?: string | null;
  categoryID?: number | null;
  categoryName?: string | null;
  categoryNameAr?: string | null;
  toothNumbers: string;
  shadeID?: number | null;
  shadeCode?: string | null;
  shadeNote?: string | null;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  notes?: string | null;
}

export interface CaseStepDto {
  stepID: number;
  itemID?: number | null;
  stageTypeID: number;
  productName?: string | null;
  productNameAr?: string | null;
  stageName: string;
  stageNameAr?: string | null;
  sortOrder: number;
  technicianID?: number | null;
  technicianName?: string | null;
  technicianNameAr?: string | null;
  assignedAt?: string | null;
  assignedByUserID?: number | null;
  assignedByName?: string | null;
  dueAt?: string | null;
  attemptNumber: number;
  status: string;
  phase: string;
  startedAt?: string | null;
  completedAt?: string | null;
  durationMinutes?: number | null;
  laborCost: number;
  qcPassed?: boolean | null;
  isQCStage: boolean;
  remarks?: string | null;
}

export interface CaseDto {
  caseID: number;
  caseNumber: string;
  clinicID: number;
  dentistID: number;
  patientID?: number | null;
  patientNameFree?: string | null;
  clinicName: string;
  clinicNameAr?: string | null;
  dentistName: string;
  dentistNameAr?: string | null;
  patientName?: string | null;
  patientNameAr?: string | null;
  receivedDate: string;
  trialDate?: string | null;
  dueDate: string;
  deliveredDate?: string | null;
  priority: string;
  status: string;
  clinicalNotes?: string | null;
  specialInstructions?: string | null;
  impressionType?: string | null;
  totalPrice: number;
  totalCost: number;
  profitMargin: number;
  caseTypeID?: number | null;
  caseTypeName?: string | null;
  caseTypeNameAr?: string | null;
  technicianWageCap?: number | null;
  technicianWageTotal: number;
  technicianWageAccrued: number;
  trialRequired: boolean;
  trialStatus: string;
  currentTrialRound: number;
  caseRequestID?: number | null;
  requestNumber?: string | null;
  items: CaseItemDto[];
  steps: CaseStepDto[];
  stageLogs: CaseStageLogDto[];
  trials: CaseTrialDto[];
  events: CaseEventDto[];
}

export interface CreateCasePayload {
  clinicID: number;
  dentistID: number;
  patientID?: number | null;
  patientNameFree?: string | null;
  receivedDate?: string | null;
  trialDate?: string | null;
  dueDate: string;
  priority: number;
  clinicalNotes?: string | null;
  specialInstructions?: string | null;
  impressionType?: string | null;
  caseTypeID?: number | null;
  technicianWageCap?: number | null;
  items: Array<{
    /** Present when updating an existing case item. */
    itemID?: number | null;
    productID: number;
    toothNumbers: string;
    shadeID?: number | null;
    shadeNote?: string | null;
    quantity: number;
    unitPrice: number;
    notes?: string | null;
  }>;
}

/** The edit endpoint accepts the same shape as create, plus item IDs to update lines. */
export type UpdateCasePayload = CreateCasePayload;

export interface ClinicDto {
  clinicID: number;
  clinicName: string;
  clinicNameAr?: string | null;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  taxNumber?: string | null;
  paymentTerms: string;
  creditLimit: number;
  balanceDue: number;
  portalEnabled: boolean;
  isActive: boolean;
  dentistCount: number;
  caseCount: number;
}

export interface ClinicPayload {
  clinicName: string;
  clinicNameAr?: string | null;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  taxNumber?: string | null;
  paymentTerms: number;
  creditLimit: number;
  isActive?: boolean;
}

export interface DentistDto {
  dentistID: number;
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  fullName: string;
  fullNameAr?: string;
  specialty?: string | null;
  phone?: string | null;
  email?: string | null;
  licenseNumber?: string | null;
  isActive: boolean;
  clinicID?: number | null;
  clinicName?: string | null;
  caseCount: number;
}

export interface DentistPayload {
  clinicID?: number | null;
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  specialty?: string | null;
  phone?: string | null;
  email?: string | null;
  licenseNumber?: string | null;
  isActive?: boolean;
}

export interface PatientDto {
  patientID: number;
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  fullName: string;
  fullNameAr?: string;
  dateOfBirth?: string | null;
  gender?: string | null;
  phone?: string | null;
  notes?: string | null;
  clinicID?: number | null;
  clinicName?: string | null;
  caseCount: number;
}

export interface PatientPayload {
  clinicID?: number | null;
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  dateOfBirth?: string | null;
  gender?: number | null;
  phone?: string | null;
  notes?: string | null;
}

export interface ProductDto {
  productID: number;
  productCode: string;
  productName: string;
  productNameAr?: string | null;
  categoryID?: number | null;
  categoryName?: string | null;
  categoryNameAr?: string | null;
  unitID?: number | null;
  unitName?: string | null;
  material?: string | null;
  basePrice: number;
  turnaroundDays: number;
  requiresShade: boolean;
  isActive: boolean;
  materialCost?: number;
}

export interface ProductCategoryDto {
  categoryID: number;
  categoryName: string;
  categoryNameAr?: string | null;
  description?: string | null;
  productCount: number;
}

export interface ProductCategoryPayload {
  categoryName: string;
  categoryNameAr?: string | null;
  description?: string | null;
}

export interface ProductPayload {
  categoryID?: number | null;
  unitID?: number | null;
  productCode: string;
  productName: string;
  productNameAr?: string | null;
  material?: string | null;
  basePrice: number;
  turnaroundDays: number;
  requiresShade?: boolean;
  isActive?: boolean;
}

export interface UnitDto {
  unitID: number;
  name: string;
  nameAr?: string | null;
  symbol: string;
  isActive: boolean;
  usageCount: number;
}

export interface UnitPayload {
  name: string;
  nameAr?: string | null;
  symbol?: string;
  isActive?: boolean;
}

export interface SupplierDto {
  supplierID: number;
  supplierName: string;
  supplierNameAr?: string | null;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  isActive: boolean;
  materialCount: number;
  balance: number;
}

export interface SupplierPayload {
  supplierName: string;
  supplierNameAr?: string | null;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  isActive?: boolean;
}

export interface ProductMaterialDto {
  id: number;
  productID: number;
  materialID?: number | null;
  materialName?: string | null;
  unit?: string | null;
  unitCost: number;
  qtyPerUnit: number;
  lineCost: number;
  notes?: string | null;
}

export interface ProductMaterialPayload {
  materialID: number;
  qtyPerUnit: number;
  notes?: string | null;
}

export interface ProductStageDto {
  productStageID: number;
  stageTypeID: number;
  stageName: string;
  sortOrder: number;
  isRequired: boolean;
}

export interface SaveProductStageItem {
  stageTypeID: number;
  sortOrder: number;
  isRequired: boolean;
}

export interface MaterialDto {
  materialID: number;
  supplierID?: number | null;
  unitID?: number | null;
  unitName?: string | null;
  materialName: string;
  materialNameAr?: string | null;
  materialType: string;
  unit: string;
  qtyOnHand: number;
  minStockLevel: number;
  reorderQty: number;
  unitCost: number;
  stockValue: number;
  stockStatus: string;
  supplierName?: string | null;
  isActive: boolean;
}

export interface SupplierLookupDto {
  supplierID: number;
  supplierName: string;
}

export interface MaterialPayload {
  supplierID?: number | null;
  unitID?: number | null;
  materialName: string;
  materialNameAr?: string | null;
  materialType: number;
  unit: string;
  minStockLevel: number;
  reorderQty: number;
  unitCost: number;
  isActive?: boolean;
}

export interface MovementPayload {
  materialID: number;
  movementType: number;
  qty: number;
  unitCost: number;
  caseID?: number | null;
  purchaseID?: number | null;
  reference?: string | null;
  notes?: string | null;
}

export interface InventoryMovementDto {
  movementID: number;
  materialID: number;
  materialName: string;
  movementType: string;
  qty: number;
  unitCost: number;
  totalCost: number;
  movementDate: string;
  caseID?: number | null;
  purchaseID?: number | null;
  reference?: string | null;
  notes?: string | null;
  sourceType: string;
}

export interface StockAlertDto {
  alertID: number;
  materialName: string;
  alertType: string;
  currentQty: number;
  minLevel: number;
  isResolved: boolean;
  createdAt: string;
}

export interface InvoiceListDto {
  invoiceID: number;
  invoiceNumber: string;
  clinicName: string;
  invoiceDate: string;
  dueDate: string;
  totalAmount: number;
  balance: number;
  status: string;
}

export interface InvoiceLineDto {
  lineID: number;
  description: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
  lineTotal: number;
}

export interface InvoiceDto extends InvoiceListDto {
  clinicID: number;
  clinicContactPerson?: string | null;
  clinicPhone?: string | null;
  clinicEmail?: string | null;
  clinicAddress?: string | null;
  clinicTaxNumber?: string | null;
  notes?: string | null;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  amountPaid: number;
  lines: InvoiceLineDto[];
}

export interface InvoicePayload {
  clinicID: number;
  dueDate: string;
  periodStart?: string | null;
  periodEnd?: string | null;
  discountAmount?: number;
  taxAmount?: number;
  notes?: string | null;
  lines: Array<{
    caseID?: number | null;
    itemID?: number | null;
    description: string;
    quantity: number;
    unitPrice: number;
    discountPct?: number;
  }>;
}

export interface PaymentPayload {
  invoiceID: number;
  amount: number;
  method: number;
  reference?: string | null;
  notes?: string | null;
}

export interface PaymentListDto {
  paymentID: number;
  invoiceID?: number | null;
  invoiceNumber: string;
  clinicName: string;
  paymentDate: string;
  amount: number;
  method: string;
  reference?: string | null;
  notes?: string | null;
}

export interface CashAccountDto {
  cashAccountID: number;
  name: string;
  nameAr?: string | null;
  type: string;
  openingBalance: number;
  currentBalance: number;
  isActive: boolean;
  transactionCount: number;
}

export interface CashTransactionDto {
  cashTransactionID: number;
  cashAccountID: number;
  cashAccountName: string;
  transactionDate: string;
  direction: string;
  amount: number;
  category: string;
  partyType?: string | null;
  partyID?: number | null;
  partyName?: string | null;
  reference?: string | null;
  description?: string | null;
  sourceType?: string | null;
  sourceID?: number | null;
  transferGroupID?: string | null;
  createdByUserID?: number | null;
  createdByUserName?: string | null;
}

export interface CashSummaryDto {
  totalCash: number;
  totalBank: number;
  total: number;
  accounts: CashAccountDto[];
}

export interface CreateCashAccountPayload {
  name: string;
  nameAr?: string | null;
  type: CashAccountType;
  openingBalance: number;
  isActive?: boolean;
}

export interface CreateCashAccountDto {
  cashAccountID: number;
  name: string;
  nameAr?: string | null;
  type: string;
  openingBalance: number;
  currentBalance: number;
  isActive: boolean;
}

export interface UpdateCashAccountCommandData {
  cashAccountID: number;
  name: string;
  nameAr?: string | null;
  type: string;
  openingBalance: number;
  isActive: boolean;
}

export interface CreateTransferPayload {
  fromCashAccountID: number;
  toCashAccountID: number;
  amount: number;
  date?: string | null;
  description?: string | null;
  reference?: string | null;
}

export interface TransferGroupDto {
  transferGroupID: string;
  fromAccountName: string;
  toAccountName: string;
  amount: number;
  directionFrom: string;
  directionTo: string;
}

export interface CashSummaryReportDto {
  totalCash: number;
  totalBank: number;
  total: number;
  accountCount: number;
}

export interface CashTransactionFormValues {
  cashAccountID: number;
  direction: CashDirection;
  amount: number;
  category: CashTransactionCategory;
  partyType?: PartyType;
  partyID?: number | null;
  reference?: string | null;
  description?: string | null;
}

export interface TechnicianDto {
  technicianID: number;
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  fullName: string;
  fullNameAr?: string;
  specialization?: string | null;
  hourlyRate: number;
  monthlySalary: number;
  dailyCapacity: number;
  phone?: string | null;
  email?: string | null;
  isActive: boolean;
  hiredAt?: string | null;
  activeCases: number;
  totalCases: number;
}

export interface TechnicianPayload {
  firstName: string;
  lastName: string;
  firstNameAr?: string | null;
  lastNameAr?: string | null;
  specialization?: string | null;
  hourlyRate: number;
  monthlySalary: number;
  dailyCapacity: number;
  phone?: string | null;
  email?: string | null;
  hiredAt?: string | null;
  isActive?: boolean;
}

export type TechnicianWageType = 'Percentage' | 'FixedAmount';
export type TechnicianAccrualStatus = 'Pending' | 'Accrued' | 'Reversed';

export interface TechnicianBalanceDto {
  technicianID: number;
  technicianName: string;
  specialization?: string | null;
  isActive: boolean;
  percentageAmount: number;
  fixedAmount: number;
  pendingAmount: number;
  accruedAmount: number;
  reversedAmount: number;
  totalAmount: number;
  stageCount: number;
  pendingCount: number;
  accruedCount: number;
  lastAccruedAt?: string | null;
}

export interface TechnicianStatementLineDto {
  stageLogID: number;
  caseID: number;
  caseNumber: string;
  clinicName: string;
  stageName: string;
  productName?: string | null;
  wageType: TechnicianWageType;
  accrualStatus: TechnicianAccrualStatus;
  rate: number;
  baseAmount: number;
  quantity: number;
  calculatedAmount: number;
  reworkFactor: number;
  finalAmount: number;
  isRework: boolean;
  createdAt: string;
  accruedAt?: string | null;
}

export interface TechnicianStatementDto {
  technicianID: number;
  technicianName: string;
  specialization?: string | null;
  from?: string | null;
  to?: string | null;
  percentageAmount: number;
  fixedAmount: number;
  pendingAmount: number;
  accruedAmount: number;
  reversedAmount: number;
  totalAmount: number;
  lineCount: number;
  lines: TechnicianStatementLineDto[];
}

export interface WorkStageDto {
  stageTypeID: number;
  stageName: string;
  stageNameAr?: string | null;
  defaultDuration?: number | null;
  sortOrder: number;
  isQCStage: boolean;
  phase: string;
}

export interface WorkStagePayload {
  stageName: string;
  stageNameAr?: string | null;
  defaultDuration?: number | null;
  sortOrder: number;
  isQCStage?: boolean;
  phase?: number;
}

export interface StatusCountDto {
  status: string;
  count: number;
}

export interface RevenueReportDto {
  period: string;
  revenue: number;
  cost: number;
  profit: number;
  profitMargin: number;
  caseCount: number;
}

export interface DashboardReportDto {
  totalCases: number;
  newCasesToday: number;
  completedCasesToday: number;
  pendingCases: number;
  inProgressCases: number;
  readyCases: number;
  overdueCases: number;
  todayRevenue: number;
  monthRevenue: number;
  outstandingBalance: number;
  totalInventoryValue: number;
  lowStockCount: number;
  totalClinics: number;
  totalDentists: number;
  totalPatients: number;
  pendingInvoices: number;
  completedCases: number;
  statusBreakdown: StatusCountDto[];
  recentCases: CaseListDto[];
  overdueInvoices: InvoiceListDto[];
  stockAlerts: StockAlertDto[];
}

export interface LabSettingsDto {
  labID: number;
  labCode: string;
  labName: string;
  labNameAr?: string | null;
  ownerName: string;
  ownerNameAr?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  addressAr?: string | null;
  country?: string | null;
  countryAr?: string | null;
  city?: string | null;
  cityAr?: string | null;
  currency: string;
  trialSlaDays: number;
  logoURL?: string | null;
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
  printPaperSize: string;
  printOrientation: string;
  subscriptionPlan: string;
  subscriptionExpiry?: string | null;
  isActive: boolean;
}

export interface LabSettingsPayload {
  labName: string;
  labNameAr?: string | null;
  ownerName: string;
  ownerNameAr?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  addressAr?: string | null;
  country?: string | null;
  countryAr?: string | null;
  city?: string | null;
  cityAr?: string | null;
  currency?: string | null;
  trialSlaDays?: number;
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
  printPaperSize: string;
  printOrientation: string;
}

export interface ClinicARReportDto {
  clinicID: number;
  clinicName: string;
  paymentTerms: string;
  totalInvoices: number;
  totalBilled: number;
  totalPaid: number;
  outstandingBalance: number;
  overdueAmount: number;
  latestDueDate?: string | null;
}

export interface TechnicianPerformanceDto {
  technicianID: number;
  technicianName: string;
  specialization?: string | null;
  totalSteps: number;
  totalMinutes?: number | null;
  totalLaborCost: number;
  avgMinutesPerStep?: number | null;
  passedQC: number;
  failedQC: number;
  qcPassRate: number;
}

// ---- P0 monitoring reports ----

export interface CaseAgingKpisDto {
  totalCases: number;
  wip: number;
  overdue: number;
  dueToday: number;
  delivered: number;
  avgAgeDays: number;
  avgOverdueDays: number;
  onTimeRate: number;
}

export interface AgingBucketDto {
  key: string;
  count: number;
}

export interface CaseAgingRowDto {
  caseID: number;
  caseNumber: string;
  clinicName: string;
  dentistName: string;
  status: string;
  priority: string;
  currentStage: string;
  currentTechnician: string;
  receivedDate: string;
  dueDate: string;
  deliveredDate?: string | null;
  daysInPipeline: number;
  daysOverdue: number;
}

export interface CaseAgingReportDto {
  kpis: CaseAgingKpisDto;
  buckets: AgingBucketDto[];
  rows: CaseAgingRowDto[];
}

export interface ArAgingKpisDto {
  totalOutstanding: number;
  overdueAmount: number;
  over90Amount: number;
  clinicsWithBalance: number;
  overdueShare: number;
}

export interface ArAgingRowDto {
  clinicID: number;
  clinicName: string;
  current: number;
  days1To30: number;
  days31To60: number;
  days61To90: number;
  over90: number;
  totalOutstanding: number;
  overdueAmount: number;
  oldestDueDate?: string | null;
}

export interface ArAgingReportDto {
  kpis: ArAgingKpisDto;
  rows: ArAgingRowDto[];
}

export interface ReworkKpisDto {
  totalReworks: number;
  reworkRate: number;
  totalCost: number;
  warrantyCoveredCost: number;
  pendingReworks: number;
}

export interface ReworkGroupRowDto {
  groupKey: string;
  count: number;
  cost: number;
  share: number;
}

export interface ReworkRowDto {
  reworkID: number;
  caseID: number;
  caseNumber: string;
  clinicName: string;
  technicianName: string;
  reason: string;
  faultSide: string;
  requestDate: string;
  status: string;
  reworkCost: number;
  isCoveredByWarranty: boolean;
}

export interface ReworkReportDto {
  kpis: ReworkKpisDto;
  groups: ReworkGroupRowDto[];
  rows: ReworkRowDto[];
}

export interface QcKpisDto {
  inspected: number;
  passed: number;
  failed: number;
  passRate: number;
  avgDurationHours: number;
}

export interface QcTechnicianRowDto {
  technicianID?: number | null;
  technicianName: string;
  inspected: number;
  passed: number;
  failed: number;
  passRate: number;
  avgDurationHours: number;
  lastFailureAt?: string | null;
}

export interface QcTrendDto {
  period: string;
  inspected: number;
  passed: number;
  failed: number;
  passRate: number;
}

export interface QcReportDto {
  kpis: QcKpisDto;
  rows: QcTechnicianRowDto[];
  trend: QcTrendDto[];
}

export interface WorkloadRowDto {
  technicianID: number;
  technicianName: string;
  specialization: string;
  dailyCapacity: number;
  openSteps: number;
  overdueSteps: number;
  dueToday: number;
  avgOpenDays: number;
  oldestOpenDays: number;
  utilization: number;
}

export interface WorkloadReportDto {
  totalOpenSteps: number;
  totalOverdueSteps: number;
  rows: WorkloadRowDto[];
}

export interface OpsKpiTrendDto {
  period: string;
  received: number;
  delivered: number;
  onTimeRate: number;
  avgTurnaroundDays: number;
}

export interface OpsKpiReportDto {
  from: string;
  to: string;
  received: number;
  delivered: number;
  cancelled: number;
  wip: number;
  onTimeDelivered: number;
  lateDelivered: number;
  onTimeRate: number;
  avgTurnaroundDays: number;
  reworkRate: number;
  qcPassRate: number;
  cancellationRate: number;
  trend: OpsKpiTrendDto[];
}

// ---- P1 financial & operational reports ----

export interface CaseProfitReportDto {
  caseID: number;
  caseNumber: string;
  clinicName: string;
  dentistName: string;
  status: string;
  receivedDate: string;
  dueDate: string;
  totalPrice: number;
  materialCost: number;
  laborCost: number;
  totalCost: number;
  profitMargin: number;
}

export interface ProfitabilityKpisDto {
  caseCount: number;
  revenue: number;
  materialCost: number;
  laborCost: number;
  totalCost: number;
  profit: number;
  margin: number;
}

export interface ProfitabilityGroupRowDto {
  groupKey: string;
  caseCount: number;
  revenue: number;
  materialCost: number;
  laborCost: number;
  totalCost: number;
  profit: number;
  margin: number;
}

export interface ProfitabilityReportDto {
  kpis: ProfitabilityKpisDto;
  groups: ProfitabilityGroupRowDto[];
  rows: CaseProfitReportDto[];
}

export interface ObligationsKpisDto {
  totalPayables: number;
  totalReceivables: number;
  overduePayables: number;
  overdueReceivables: number;
  dueNext30Days: number;
}

export interface ObligationCategoryDto {
  category: string;
  direction: string;
  amount: number;
  count: number;
}

export interface ObligationBucketDto {
  key: string;
  payables: number;
  receivables: number;
}

export interface ObligationRowDto {
  category: string;
  direction: string;
  reference: string;
  partyName: string;
  dueDate?: string | null;
  daysOverdue: number;
  bucket: string;
  amount: number;
  status: string;
}

export interface ObligationsReportDto {
  asOf: string;
  kpis: ObligationsKpisDto;
  categories: ObligationCategoryDto[];
  buckets: ObligationBucketDto[];
  rows: ObligationRowDto[];
}

export interface InventoryUsageKpisDto {
  totalConsumedCost: number;
  totalInQty: number;
  totalOutQty: number;
  materialsTracked: number;
  lowStockCount: number;
  stockValue: number;
}

export interface InventoryUsageRowDto {
  materialID: number;
  materialName: string;
  unit: string;
  inQty: number;
  outQty: number;
  returnQty: number;
  scrapQty: number;
  adjustQty: number;
  consumptionCost: number;
  currentQty: number;
  minStockLevel: number;
  isLow: boolean;
}

export interface InventoryUsageTrendDto {
  period: string;
  consumptionCost: number;
  outQty: number;
}

export interface InventoryUsageReportDto {
  kpis: InventoryUsageKpisDto;
  rows: InventoryUsageRowDto[];
  trend: InventoryUsageTrendDto[];
}

export interface ProcurementKpisDto {
  purchaseCount: number;
  totalAmount: number;
  paidAmount: number;
  outstanding: number;
  openCount: number;
  overdueCount: number;
  avgLeadTimeDays: number;
}

export interface ProcurementSupplierRowDto {
  supplierID: number;
  supplierName: string;
  purchaseCount: number;
  totalAmount: number;
  paidAmount: number;
  outstanding: number;
  openCount: number;
  overdueCount: number;
  avgLeadTimeDays: number;
}

export interface ProcurementTrendDto {
  period: string;
  totalAmount: number;
  count: number;
}

export interface ProcurementPurchaseRowDto {
  purchaseID: number;
  purchaseNumber: string;
  supplierName: string;
  purchaseDate: string;
  dueDate?: string | null;
  totalAmount: number;
  amountPaid: number;
  balance: number;
  status: string;
  paymentStatus: string;
  receivedAt?: string | null;
  leadTimeDays?: number | null;
  isOverdue: boolean;
}

export interface ProcurementReportDto {
  kpis: ProcurementKpisDto;
  suppliers: ProcurementSupplierRowDto[];
  trend: ProcurementTrendDto[];
  rows: ProcurementPurchaseRowDto[];
}

export interface CollectionsKpisDto {
  totalCollected: number;
  paymentCount: number;
  avgPayment: number;
  clinicsPaid: number;
  methodsUsed: number;
}

export interface CollectionsMethodRowDto {
  method: string;
  count: number;
  amount: number;
  share: number;
}

export interface CollectionsClinicRowDto {
  clinicID: number;
  clinicName: string;
  count: number;
  amount: number;
}

export interface CollectionsTrendDto {
  period: string;
  count: number;
  amount: number;
}

export interface CollectionRowDto {
  paymentID: number;
  paymentDate: string;
  clinicName: string;
  invoiceNumber: string;
  amount: number;
  method: string;
  reference?: string | null;
}

export interface CollectionsReportDto {
  from: string;
  to: string;
  kpis: CollectionsKpisDto;
  methods: CollectionsMethodRowDto[];
  clinics: CollectionsClinicRowDto[];
  trend: CollectionsTrendDto[];
  rows: CollectionRowDto[];
}

export interface CaseRequestsKpisDto {
  totalRequests: number;
  pending: number;
  accepted: number;
  rejected: number;
  cancelled: number;
  converted: number;
  conversionRate: number;
  avgResponseHours: number;
}

export interface CaseRequestTrendDto {
  period: string;
  submitted: number;
  accepted: number;
  rejected: number;
}

export interface CaseRequestRowDto {
  caseRequestID: number;
  requestNumber: string;
  clinicName: string;
  dentistName: string;
  submittedAt: string;
  dueDate: string;
  status: string;
  reviewedAt?: string | null;
  responseHours?: number | null;
  converted: boolean;
  caseNumber?: string | null;
  rejectionReason?: string | null;
}

export interface CaseRequestsReportDto {
  kpis: CaseRequestsKpisDto;
  trend: CaseRequestTrendDto[];
  rows: CaseRequestRowDto[];
}

export interface CustodyKpisDto {
  totalCustodies: number;
  openCustodies: number;
  overdueSettlements: number;
  totalAmount: number;
  settledAmount: number;
  outstanding: number;
  overSettled: number;
}

export interface CustodyRowDto {
  custodyID: number;
  custodyNumber: string;
  holderName: string;
  type: string;
  amount: number;
  settledAmount: number;
  outstanding: number;
  custodyDate: string;
  status: string;
  daysOpen: number;
  lastSettlementDate?: string | null;
}

export interface CustodyReportDto {
  asOf: string;
  kpis: CustodyKpisDto;
  rows: CustodyRowDto[];
}

// ---- P2 compliance & audit reports ----

export interface AuditKpisDto {
  totalChanges: number;
  inserts: number;
  updates: number;
  deletes: number;
  priceChanges: number;
  distinctUsers: number;
  distinctTables: number;
}

export interface AuditBreakdownDto {
  key: string;
  count: number;
}

export interface AuditUserBreakdownDto {
  userID?: number | null;
  userName: string;
  count: number;
  deletes: number;
}

export interface AuditTrendDto {
  period: string;
  inserts: number;
  updates: number;
  deletes: number;
}

export interface AuditRowDto {
  logID: number;
  tableName: string;
  recordID: number;
  action: string;
  changedByUserID?: number | null;
  changedByUserName?: string | null;
  changedAt: string;
  changedFields: string[];
  fieldCount: number;
  isPriceChange: boolean;
  isDeletion: boolean;
}

export interface AuditReportDto {
  from: string;
  to: string;
  kpis: AuditKpisDto;
  tables: AuditBreakdownDto[];
  actions: AuditBreakdownDto[];
  users: AuditUserBreakdownDto[];
  trend: AuditTrendDto[];
  rows: AuditRowDto[];
}

export interface UserActivityKpisDto {
  totalUsers: number;
  activeUsers: number;
  inactiveUsers: number;
  neverLoggedIn: number;
  loggedInInPeriod: number;
  usersWithActivity: number;
  dormantUsers: number;
  auditEvents: number;
}

export interface UserActivityRoleRowDto {
  roleID: number;
  roleName: string;
  users: number;
  activeUsers: number;
  auditEvents: number;
}

export interface UserActivityTrendDto {
  period: string;
  auditEvents: number;
  activeUsers: number;
}

export interface UserActivityRowDto {
  userID: number;
  fullName: string;
  userName: string;
  roleName: string;
  isActive: boolean;
  lastLogin?: string | null;
  lastActivityAt?: string | null;
  auditEvents: number;
  sessions: number;
  daysSinceLogin?: number | null;
  status: string;
}

export interface UserActivityReportDto {
  from: string;
  to: string;
  kpis: UserActivityKpisDto;
  roles: UserActivityRoleRowDto[];
  trend: UserActivityTrendDto[];
  rows: UserActivityRowDto[];
}

export interface NotificationHealthKpisDto {
  totalNotifications: number;
  unread: number;
  read: number;
  unreadRate: number;
  last30Days: number;
  staleUnread: number;
  activeRules: number;
  inactiveRules: number;
  rulesWithoutTargets: number;
}

export interface NotificationTypeRowDto {
  type: string;
  total: number;
  unread: number;
  read: number;
  lastSentAt?: string | null;
}

export interface NotificationRuleRowDto {
  ruleID: number;
  name: string;
  type: string;
  isActive: boolean;
  isCritical: boolean;
  channels: string;
  targetCount: number;
  notificationCount: number;
  unreadCount: number;
  lastSentAt?: string | null;
}

export interface NotificationHealthTrendDto {
  period: string;
  sent: number;
  read: number;
}

export interface NotificationHealthReportDto {
  generatedAt: string;
  kpis: NotificationHealthKpisDto;
  types: NotificationTypeRowDto[];
  rules: NotificationRuleRowDto[];
  trend: NotificationHealthTrendDto[];
}

export interface DataQualityKpisDto {
  totalIssues: number;
  critical: number;
  warning: number;
  info: number;
  passedChecks: number;
  totalChecks: number;
}

export interface DataQualityCheckDto {
  key: string;
  severity: string;
  count: number;
}

export interface DataQualityIssueDto {
  key: string;
  severity: string;
  area: string;
  entityType: string;
  entityID: number;
  reference: string;
  description: string;
  detectedAt?: string | null;
}

export interface DataQualityReportDto {
  generatedAt: string;
  kpis: DataQualityKpisDto;
  checks: DataQualityCheckDto[];
  rows: DataQualityIssueDto[];
}

export interface SalaryAccrualKpisDto {
  logCount: number;
  pendingLogCount: number;
  accruedLogCount: number;
  pendingAmount: number;
  accruedAmount: number;
  totalAmount: number;
  paidAmount: number;
  outstanding: number;
  technicianCount: number;
}

export interface SalaryAccrualRowDto {
  technicianID: number;
  name: string;
  logCount: number;
  pendingLogCount: number;
  pendingAmount: number;
  accruedAmount: number;
  totalAmount: number;
  paidAmount: number;
  variance: number;
}

export interface SalaryAccrualTrendDto {
  period: string;
  accruedAmount: number;
  paidAmount: number;
  logCount: number;
}

export interface SalaryAccrualReportDto {
  year: number;
  month: number;
  kpis: SalaryAccrualKpisDto;
  technicians: SalaryAccrualRowDto[];
  trend: SalaryAccrualTrendDto[];
}

export interface WarrantyImpactKpisDto {
  policies: number;
  coveredReworks: number;
  uncoveredReworks: number;
  coverageRate: number;
  coveredCost: number;
  uncoveredCost: number;
  totalReworkCost: number;
  affectedCases: number;
}

export interface WarrantyPolicyRowDto {
  policyID: number;
  productID?: number | null;
  productName: string;
  warrantyMonths: number;
  coverageDetails?: string | null;
  reworkCount: number;
  coveredCount: number;
  coveredCost: number;
  uncoveredCost: number;
}

export interface WarrantyImpactTrendDto {
  period: string;
  covered: number;
  uncovered: number;
  coveredCost: number;
}

export interface WarrantyReworkRowDto {
  reworkID: number;
  caseNumber: string;
  clinicName: string;
  productName?: string | null;
  requestDate: string;
  reason: string;
  faultSide?: string | null;
  isCoveredByWarranty: boolean;
  reworkCost: number;
  status: string;
  warrantyMonths?: number | null;
}

export interface WarrantyImpactReportDto {
  from: string;
  to: string;
  kpis: WarrantyImpactKpisDto;
  policies: WarrantyPolicyRowDto[];
  trend: WarrantyImpactTrendDto[];
  rows: WarrantyReworkRowDto[];
}

// ---- User management / roles / permissions ----

export interface UserListDto {
  userID: number;
  username: string;
  fullName: string;
  email: string;
  roleId: number;
  roleName: string;
  labID: number;
  labName: string;
  isActive: boolean;
  lastLogin?: string | null;
  createdAt: string;
  linkedEntityID?: number | null;
  linkedEntityType?: string | null;
  monthlySalary: number;
}

export interface CreateUserPayload {
  username: string;
  password: string;
  fullName: string;
  email?: string | null;
  roleId: number;
  isActive: boolean;
  linkedEntityID?: number | null;
  linkedEntityType?: string | null;
  monthlySalary: number;
}

export interface UpdateUserPayload {
  fullName: string;
  email?: string | null;
  roleId: number;
  isActive: boolean;
  newPassword?: string | null;
  linkedEntityID?: number | null;
  linkedEntityType?: string | null;
  monthlySalary: number;
}

export interface RoleDto {
  roleID: number;
  name: string;
  isActive: boolean;
  userCount: number;
  permissions: string[];
}

export interface RolePayload {
  name: string;
  isActive: boolean;
  permissions: string[];
}

export interface PermissionDto {
  module: string;
  action: string;
  key: string;
}

export interface AuditLogDto {
  logID: number;
  tableName: string;
  recordID: number;
  action: string;
  changedByUserID?: number | null;
  changedByUserName?: string | null;
  changedAt: string;
  oldValues?: string | null;
  newValues?: string | null;
}

export interface PermissionGroupDto {
  module: string;
  permissions: PermissionDto[];
}

// ---- Case requests (طلب) ----

export interface CaseRequestListDto {
  caseRequestID: number;
  requestNumber: string;
  clinicName: string;
  dentistName: string;
  patientName?: string | null;
  productName?: string | null;
  status: string;
  priority: string;
  dueDate: string;
  submittedAt: string;
  itemCount: number;
  attachmentCount: number;
  rejectionReason?: string | null;
  caseID?: number | null;
  caseNumber?: string | null;
}

export interface CaseRequestItemDto {
  caseRequestItemID: number;
  productID: number;
  productName: string;
  toothNumbers: string;
  shadeID?: number | null;
  shadeCode?: string | null;
  shadeNote?: string | null;
  quantity: number;
  unitPrice?: number | null;
  lineTotal?: number | null;
  notes?: string | null;
}

export interface CaseRequestAttachmentDto {
  attachmentID: number;
  fileName: string;
  contentType: string;
  fileSize: number;
  url: string;
  createdAt: string;
}

export interface CaseRequestDto {
  caseRequestID: number;
  requestNumber: string;
  clinicID: number;
  clinicName: string;
  dentistID: number;
  dentistName: string;
  patientID?: number | null;
  patientName?: string | null;
  requestedByName: string;
  submittedAt: string;
  dueDate: string;
  priority: string;
  impressionType?: string | null;
  clinicalNotes?: string | null;
  specialInstructions?: string | null;
  status: string;
  rejectionReason?: string | null;
  reviewedByName?: string | null;
  reviewedAt?: string | null;
  caseID?: number | null;
  caseNumber?: string | null;
  items: CaseRequestItemDto[];
  attachments: CaseRequestAttachmentDto[];
}

export interface CaseRequestItemPayload {
  productID: number;
  toothNumbers: string;
  shadeID?: number | null;
  shadeNote?: string | null;
  quantity: number;
  unitPrice?: number | null;
  notes?: string | null;
}

export interface CaseRequestPayload {
  clinicID?: number | null;
  dentistID?: number | null;
  patientID?: number | null;
  patientNameFree?: string | null;
  dueDate: string;
  priority: number;
  impressionType?: string | null;
  clinicalNotes?: string | null;
  specialInstructions?: string | null;
  items: CaseRequestItemPayload[];
}

export interface CaseRequestAcceptResultDto {
  caseID: number;
  caseNumber: string;
}

export interface ShadeDto {
  shadeID: number;
  system: string;
  shadeCode: string;
  description?: string | null;
}

export interface LookupItemDto {
  value: number;
  label: string;
}

export type CashDirection = 'In' | 'Out';
export type CashTransactionCategory = 'InvoicePayment' | 'PurchasePayment' | 'Expense' | 'Salary' | 'ReceiptVoucher' | 'PaymentVoucher' | 'CustodyOut' | 'CustodyReturn' | 'Transfer' | 'Adjustment';
export type PartyType = 'Clinic' | 'Supplier' | 'Employee' | 'Other';

export type CashAccountType = 'Cash' | 'Bank';

export interface UpdateCaseStepPayload {
  status: number;
  technicianID?: number | null;
  remarks?: string | null;
  qcPassed?: boolean | null;
  isRework?: boolean;
  faultSide?: number | null;
  reworkFactor?: number | null;
}

export interface AddCaseStepPayload {
  itemID?: number | null;
  stageTypeID: number;
}

export interface AssignCaseStepPayload {
  technicianID: number;
  dueAt?: string | null;
  remarks?: string | null;
}

export interface ReorderCaseStepsPayload {
  itemID?: number | null;
  stepIDs: number[];
}

export interface ExpenseDto {
  expenseID: number;
  expenseNumber: string;
  reference: string;
  amount: number;
  date: string;
  expenseCategoryID: number;
  categoryName: string;
  status: string;
  supplierID?: number | null;
  supplierName: string;
  cashAccountID: number;
  cashAccountName: string;
  notes?: string | null;
  currentBalance: number;
}

export interface SalaryPaymentDto {
  salaryPaymentID: number;
  salaryNumber: string;
  employeeID: number;
  employeeType: string;
  employeeName: string;
  paymentType: string;
  periodYear: number;
  periodMonth: number;
  basicSalary: number;
  allowances: number;
  deductions: number;
  netAmount: number;
  paymentDate: string;
  status: string;
  notes: string;
}

export interface SalaryEmployeeDto {
  employeeType: number;
  employeeID: number;
  employeeName: string;
  monthlySalary: number;
  isActive: boolean;
}

export interface VoucherDto {
  voucherID: number;
  voucherNumber: string;
  type: string;
  amount: number;
  reference?: string | null;
  description?: string | null;
  notes?: string | null;
  partyType?: string | null;
  partyID?: number | null;
  partyName?: string | null;
  cashAccountID: number;
  cashAccountName: string;
  cashTransactionID?: number | null;
  voucherDate: string;
  status: string;
}

export interface ExpenseCategoryDto {
  expenseCategoryID: number;
  name: string;
  nameAr?: string | null;
  type: string;
  defaultAmount: number;
  isActive: boolean;
}

export interface PurchaseLineDto {
  purchaseItemID: number;
  materialID: number;
  materialName: string;
  unit: string;
  qty: number;
  unitCost: number;
  lineTotal: number;
}

export interface PurchaseListItemDto {
  purchaseID: number;
  purchaseNumber: string;
  supplierID: number;
  supplierName: string;
  purchaseDate: string;
  dueDate?: string | null;
  invoiceNumber?: string | null;
  subTotal: number;
  taxAmount: number;
  totalAmount: number;
  amountPaid: number;
  balance: number;
  paymentStatus: string;
  status: string;
  itemCount: number;
}

export interface PurchaseDetailDto extends PurchaseListItemDto {
  notes?: string | null;
  receivedAt?: string | null;
  items: PurchaseLineDto[];
}

export interface PurchasePaymentDto {
  purchasePaymentID: number;
  purchaseID: number;
  amount: number;
  method: number;
  reference?: string | null;
  cashAccountID: number;
  cashAccountName: string;
  cashTransactionID?: number | null;
  paymentDate: string;
}

export interface SupplierStatementLineDto {
  purchaseID: number;
  purchaseNumber: string;
  purchaseDate: string;
  totalAmount: number;
  amountPaid: number;
  balance: number;
  status: string;
}

export interface SupplierStatementDto {
  supplierID: number;
  supplierName: string;
  totalPurchases: number;
  totalPaid: number;
  balance: number;
  purchases: SupplierStatementLineDto[];
  payments: PurchasePaymentDto[];
}

export interface CustodySettlementDto {
  settlementID: number;
  custodyID: number;
  amountSpent: number;
  amountReturned: number;
  expenseCategoryID?: number | null;
  expenseCategoryName?: string | null;
  cashAccountID?: number | null;
  cashAccountName?: string | null;
  cashTransactionID?: number | null;
  settlementDate: string;
  notes?: string | null;
}

export interface CustodyDto {
  custodyID: number;
  custodyNumber: string;
  employeeID?: number | null;
  employeeName: string;
  amount: number;
  purpose?: string | null;
  status: string;
  cashAccountID: number;
  cashAccountName: string;
  cashTransactionID?: number | null;
  custodyDate: string;
  notes?: string | null;
  totalSpent: number;
  totalReturned: number;
  remaining: number;
  settlements: CustodySettlementDto[];
}

export interface CustodyEmployeeDto {
  employeeID: number;
  employeeName: string;
}

export interface BalanceSummaryDto {
  totalReceivables: number;
  totalPayables: number;
  totalCash: number;
  totalBank: number;
  totalCashOnHand: number;
  totalCustodyOutstanding: number;
  totalSalariesDue: number;
  netPosition: number;
}

export interface ClinicBalanceDto {
  clinicID: number;
  clinicName: string;
  totalBilled: number;
  totalPaid: number;
  balance: number;
  current: number;
  days31To60: number;
  days61To90: number;
  over90: number;
}

export interface SupplierBalanceDto {
  supplierID: number;
  supplierName: string;
  totalPurchases: number;
  totalPaid: number;
  balance: number;
  current: number;
  days31To60: number;
  days61To90: number;
  over90: number;
}

export interface CashBalanceDto {
  cashAccountID: number;
  name: string;
  type: string;
  openingBalance: number;
  currentBalance: number;
}

export interface CustodyBalanceDto {
  custodyID: number;
  custodyNumber: string;
  employeeID?: number | null;
  employeeName: string;
  amount: number;
  totalSpent: number;
  totalReturned: number;
  remaining: number;
  status: string;
  custodyDate: string;
}

export interface SalaryBalanceDto {
  employeeID: number;
  employeeType: string;
  employeeName: string;
  pendingCount: number;
  totalDue: number;
}

export interface BalancesOverviewDto {
  summary: BalanceSummaryDto;
  clinics: ClinicBalanceDto[];
  suppliers: SupplierBalanceDto[];
}

// ---- Technician pricing ----

export type WageType = 1 | 2; // 1 = Percentage, 2 = FixedAmount
export type PricingUnit = 1 | 2; // 1 = PerTooth, 2 = PerCase
export type PricingBasis = 1 | 2; // 1 = NetInvoice, 2 = ListPrice

export interface CaseTypeDto {
  caseTypeID: number;
  name: string;
  nameAr?: string | null;
  code?: string | null;
  description?: string | null;
  isActive: boolean;
  caseCount: number;
}

export interface CaseTypePayload {
  name: string;
  nameAr?: string | null;
  code?: string | null;
  description?: string | null;
  isActive: boolean;
}

export interface TechnicianPricingPolicyDto {
  policyID: number;
  technicianID?: number | null;
  technicianName?: string | null;
  productCategoryID?: number | null;
  productCategoryName?: string | null;
  productID?: number | null;
  productName?: string | null;
  stageTypeID: number;
  stageName: string;
  wageType: string;
  unit: string;
  basis: string;
  rate: number;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  isActive: boolean;
  notes?: string | null;
  priority: number;
}

export interface TechnicianPricingPolicyPayload {
  technicianID?: number | null;
  productCategoryID?: number | null;
  productID?: number | null;
  stageTypeID: number;
  wageType: WageType;
  unit: PricingUnit;
  basis: PricingBasis;
  rate: number;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  isActive: boolean;
  notes?: string | null;
}

export interface CaseStageLogDto {
  stageLogID: number;
  caseStepID?: number | null;
  caseItemID?: number | null;
  productName?: string | null;
  stageTypeID: number;
  stageName: string;
  technicianID: number;
  technicianName: string;
  caseTypeID?: number | null;
  policyID?: number | null;
  wageType: string;
  unit: string;
  basis: string;
  baseAmount: number;
  quantity: number;
  rate: number;
  calculatedAmount: number;
  isRework: boolean;
  faultSide?: string | null;
  reworkFactor: number;
  finalAmount: number;
  accrualStatus: string;
  accruedAt?: string | null;
}

export interface PricingPreviewDto {
  policyID?: number | null;
  policyLevel: string;
  caseItemID?: number | null;
  productName?: string | null;
  productCategoryName?: string | null;
  wageType: string;
  unit: string;
  basis: string;
  baseAmount: number;
  quantity: number;
  rate: number;
  calculatedAmount: number;
  reworkFactor: number;
  finalAmount: number;
  alreadyAllocated: number;
  caseCap?: number | null;
}

export interface PricingPreviewRequest {
  caseID: number;
  caseItemID?: number | null;
  technicianID: number;
  stageTypeID: number;
  isRework: boolean;
  faultSide?: number | null;
  reworkFactor?: number | null;
}

export interface CaseWageSummaryDto {
  caseID: number;
  caseCap?: number | null;
  pendingTotal: number;
  accruedTotal: number;
  grandTotal: number;
  logs: CaseStageLogDto[];
}

// ---- Notifications ----

export interface NotificationDto {
  notificationID: number;
  type: string;
  title: string;
  body?: string | null;
  relatedEntity?: string | null;
  relatedID?: number | null;
  isRead: boolean;
  createdAt: string;
  templateKey?: string | null;
  templateData?: string | null;
}

export type NotificationAudienceType = 'All' | 'Role' | 'User' | 'Permission';

export interface NotificationRuleTargetDto {
  targetType: NotificationAudienceType;
  roleID?: number | null;
  userID?: number | null;
  permissionKey?: string | null;
  displayName?: string | null;
}

export interface NotificationRuleDto {
  notificationRuleID: number;
  type: string;
  name?: string | null;
  isActive: boolean;
  inAppEnabled: boolean;
  emailEnabled: boolean;
  smsEnabled: boolean;
  whatsAppEnabled: boolean;
  isCritical: boolean;
  targets: NotificationRuleTargetDto[];
}

export interface NotificationRuleTargetPayload {
  targetType: number;
  roleID?: number | null;
  userID?: number | null;
  permissionKey?: string | null;
}

export interface NotificationRulePayload {
  type: number;
  name?: string | null;
  isActive: boolean;
  inAppEnabled: boolean;
  emailEnabled: boolean;
  smsEnabled: boolean;
  whatsAppEnabled: boolean;
  isCritical: boolean;
  targets: NotificationRuleTargetPayload[];
}

export interface NotificationRuleRoleDto {
  roleID: number;
  name: string;
}

export interface NotificationRuleUserDto {
  userID: number;
  fullName: string;
  roleName?: string | null;
}

export interface NotificationRuleMetaDto {
  roles: NotificationRuleRoleDto[];
  users: NotificationRuleUserDto[];
  permissions: string[];
}

export interface NotificationPreferenceDto {
  type: string;
  inAppEnabled: boolean;
  emailEnabled: boolean;
}

export interface NotificationPreferencePayload {
  type: number;
  inAppEnabled: boolean;
  emailEnabled: boolean;
}

// ---- Backups ----

export interface BackupFileDto {
  fileName: string;
  sizeBytes: number;
  createdAt: string;
}

export interface BackupResultDto {
  success: boolean;
  fileName?: string | null;
  sizeBytes: number;
  createdAt?: string | null;
  message?: string | null;
}
// ---- Workflow (Phase 2: stage assignment, trials, events) ----

export interface CaseTrialDto {
  trialID: number;
  caseID: number;
  caseNumber: string;
  roundNumber: number;
  status: string;
  sentAt: string;
  sentByUserID?: number | null;
  sentByUserName?: string | null;
  responseDueAt?: string | null;
  decisionAt?: string | null;
  decisionByUserID?: number | null;
  decisionByUserName?: string | null;
  decisionNotes?: string | null;
  reworkRequestID?: number | null;
  isOverdue: boolean;
  patientName?: string | null;
  patientNameAr?: string | null;
  productName?: string | null;
  productNameAr?: string | null;
  toothNumbers?: string | null;
  shadeCode?: string | null;
  priority: string;
}

export interface CaseEventDto {
  eventID: number;
  caseID: number;
  caseStepID?: number | null;
  stageName?: string | null;
  stageNameAr?: string | null;
  caseTrialID?: number | null;
  reworkID?: number | null;
  eventType: string;
  fromStatus?: string | null;
  toStatus?: string | null;
  performedByUserID?: number | null;
  performedByUserName?: string | null;
  performedAt: string;
  remarks?: string | null;
}

export interface MyWorkItemDto {
  caseID: number;
  caseNumber: string;
  patientName?: string | null;
  patientNameAr?: string | null;
  productName?: string | null;
  productNameAr?: string | null;
  toothNumbers?: string | null;
  shadeCode?: string | null;
  priority: string;
  dueDate: string;
  caseStatus: string;

  stepID: number;
  itemID?: number | null;
  stageTypeID: number;
  stageName: string;
  stageNameAr?: string | null;
  phase: string;
  sortOrder: number;
  status: string;
  attemptNumber: number;
  startedAt?: string | null;
  completedAt?: string | null;
  dueAt?: string | null;
  remarks?: string | null;

  technicianID?: number | null;
  technicianName?: string | null;
  technicianNameAr?: string | null;
  isAssignedToMe: boolean;
  canStart: boolean;
  isOverdue: boolean;

  previousStageDone: boolean;
  previousStageName?: string | null;
  previousStageNameAr?: string | null;

  trialRequired: boolean;
  trialStatus: string;
  specialInstructions?: string | null;
  clinicalNotes?: string | null;
}
