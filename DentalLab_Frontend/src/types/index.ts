export interface User {
  userID: number;
  username: string;
  fullName: string;
  email: string;
  role: string;
  labID: number;
  labName: string;
  permissions: string[];
}

export interface Case {
  caseID: number;
  caseNumber: string;
  clinicName: string;
  dentistName: string;
  patientName?: string;
  receivedDate: string;
  dueDate: string;
  deliveredDate?: string;
  priority: string;
  status: string;
  clinicalNotes?: string;
  totalPrice: number;
  totalCost: number;
  profitMargin: number;
  items: CaseItem[];
  steps: CaseStep[];
}

export interface CaseItem {
  itemID: number;
  productName: string;
  toothNumbers: string;
  shadeCode?: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface CaseStep {
  stepID: number;
  stageName: string;
  technicianName?: string;
  status: string;
  startedAt?: string;
  completedAt?: string;
  durationMinutes?: number;
  laborCost: number;
  qcPassed?: boolean;
}

export interface Clinic {
  clinicID: number;
  clinicName: string;
  contactPerson?: string;
  phone?: string;
  email?: string;
  address?: string;
  taxNumber?: string;
  paymentTerms: string;
  creditLimit: number;
  balanceDue: number;
  portalEnabled: boolean;
  isActive: boolean;
  dentistCount: number;
  caseCount: number;
}

export interface Product {
  productID: number;
  productCode: string;
  productName: string;
  categoryName?: string;
  material?: string;
  basePrice: number;
  turnaroundDays: number;
  requiresShade: boolean;
  isActive: boolean;
}

export interface Material {
  materialID: number;
  materialName: string;
  materialType: string;
  unit: string;
  qtyOnHand: number;
  minStockLevel: number;
  reorderQty: number;
  unitCost: number;
  stockValue: number;
  stockStatus: string;
  supplierName?: string;
  isActive: boolean;
}

export interface Invoice {
  invoiceID: number;
  invoiceNumber: string;
  clinicName: string;
  invoiceDate: string;
  dueDate: string;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  amountPaid: number;
  balance: number;
  status: string;
  lines: InvoiceLine[];
}

export interface InvoiceLine {
  lineID: number;
  description: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
  lineTotal: number;
}

export interface DashboardData {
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
  recentCases: CaseListItem[];
  overdueInvoices: InvoiceListItem[];
  stockAlerts: StockAlert[];
}

export interface CaseListItem {
  caseID: number;
  caseNumber: string;
  clinicName: string;
  status: string;
  priority: string;
  dueDate: string;
  itemCount: number;
  totalPrice: number;
}

export interface InvoiceListItem {
  invoiceID: number;
  invoiceNumber: string;
  clinicName: string;
  invoiceDate: string;
  dueDate: string;
  totalAmount: number;
  balance: number;
  status: string;
}

export interface StockAlert {
  alertID: number;
  materialName: string;
  alertType: string;
  currentQty: number;
  minLevel: number;
  isResolved: boolean;
  createdAt: string;
}

export interface TechnicianPerformance {
  technicianID: number;
  technicianName: string;
  specialization?: string;
  totalSteps: number;
  totalMinutes?: number;
  totalLaborCost: number;
  avgMinutesPerStep?: number;
  passedQC: number;
  failedQC: number;
  qcPassRate: number;
}

export interface RevenueReport {
  period: string;
  revenue: number;
  cost: number;
  profit: number;
  profitMargin: number;
  caseCount: number;
}

export interface PaginatedList<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
