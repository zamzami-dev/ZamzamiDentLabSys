export interface Case {
  id: number;
  caseNumber: string;
  clinicId?: number;
  dentistId?: number;
  patientId?: number | null;
  patientNameFree?: string;
  caseTypeId?: number | null;
  technicianWageCap?: number | null;
  specialInstructions?: string;
  impressionType?: string;
  patientName: string;
  patientNameAr?: string;
  dentistName: string;
  dentistNameAr?: string;
  clinicName: string;
  clinicNameAr?: string;
  product: string;
  productNameAr?: string;
  material: string;
  status: CaseStatus;
  priority: Priority;
  dueDate: string;
  receivedDate: string;
  trialDate?: string;
  deliveredDate?: string;
  teeth: string;
  shade: string;
  notes: string;
  trialRequired?: boolean;
  trialStatus?: string;
  currentTrialRound?: number;
  steps: CaseStep[];
  items: CaseItem[];
}

export interface CaseItem {
  id: number;
  productID?: number;
  productName: string;
  toothNumbers: string;
  quantity: number;
  shadeID?: number | null;
  shadeNote?: string;
  unitPrice?: number;
  notes?: string;
}

export interface CaseStep {
  id: number;
  itemID?: number | null;
  stageTypeID?: number;
  productName?: string | null;
  name: string;
  sortOrder?: number;
  status: 'pending' | 'in_progress' | 'completed' | 'skipped';
  phase?: string;
  technicianID?: number | null;
  technician: string;
  assignedAt?: string;
  assignedByName?: string;
  dueAt?: string;
  attemptNumber?: number;
  startedAt?: string;
  completedAt?: string;
  isQcStage?: boolean;
  qcPassed?: boolean | null;
  remarks?: string;
}

export type CaseStatus = 'received' | 'inProgress' | 'onHold' | 'qc' | 'completed' | 'delivered' | 'cancelled';
export type Priority = 'low' | 'normal' | 'high' | 'urgent';
export type InvoiceStatus = 'draft' | 'sent' | 'paid' | 'partial' | 'overdue' | 'cancelled';
export type PaymentMethod = 'cash' | 'check' | 'bank' | 'card' | 'other';

export type CashDirection = 'In' | 'Out';
export type CashTransactionCategory = 'InvoicePayment' | 'PurchasePayment' | 'Expense' | 'Salary' | 'ReceiptVoucher' | 'PaymentVoucher' | 'CustodyOut' | 'CustodyReturn' | 'Transfer' | 'Adjustment';
export type PartyType = 'Clinic' | 'Supplier' | 'Employee' | 'Other';

export interface Clinic {
  id: number;
  name: string;
  nameAr?: string;
  contactPerson: string;
  phone: string;
  email: string;
  address: string;
  city: string;
  taxNumber: string;
  paymentTerms: string;
  creditLimit: number;
  status: 'active' | 'inactive';
  casesCount: number;
}

export interface Dentist {
  id: number;
  name: string;
  nameAr?: string;
  specialty: string;
  phone: string;
  email: string;
  licenseNumber: string;
  isActive: boolean;
  clinicId: number;
  clinicName: string;
  casesCount: number;
}

export interface Patient {
  id: number;
  name: string;
  nameAr?: string;
  phone: string;
  email: string;
  gender: 'male' | 'female' | 'other';
  dateOfBirth: string;
  age: number;
  address: string;
  notes: string;
  clinicId: number;
  dentistId: number;
  dentistName: string;
  casesCount: number;
}

export interface Product {
  id: number;
  productCode: string;
  name: string;
  nameAr?: string;
  category: string;
  categoryId: number | null;
  categoryName?: string;
  categoryNameAr?: string;
  unitId: number | null;
  unitName?: string;
  description: string;
  basePrice: number;
  turnaroundDays: number;
  requiresShade: boolean;
  status: 'active' | 'inactive';
  materialCost?: number;
}

export interface Material {
  id: number;
  name: string;
  nameAr?: string;
  type: string;
  supplier: string;
  supplierId: number | null;
  unitId: number | null;
  unit: string;
  unitPrice: number;
  stockQuantity: number;
  minStock: number;
  reorderQty: number;
  isActive: boolean;
  status: 'in_stock' | 'low_stock' | 'out_of_stock';
}

export interface Invoice {
  id: number;
  invoiceNumber: string;
  clinicId: number;
  clinicName: string;
  date: string;
  dueDate: string;
  subtotal: number;
  tax: number;
  discount: number;
  total: number;
  paid: number;
  balance: number;
  status: InvoiceStatus;
  items: InvoiceItem[];
}

export interface InvoiceItem {
  id: number;
  caseNumber: string;
  description: string;
  quantity: number;
  unitPrice: number;
  total: number;
}

export interface Payment {
  id: number;
  invoiceId: number;
  invoiceNumber: string;
  clinicName: string;
  amount: number;
  method: PaymentMethod;
  date: string;
  reference: string;
  notes: string;
}

export interface Technician {
  id: number;
  name: string;
  nameAr?: string;
  specialty: string;
  phone: string;
  email: string;
  hourlyRate: number;
  monthlySalary: number;
  dailyCapacity: number;
  hiredAt: string;
  status: 'active' | 'inactive';
  activeCases: number;
}

export interface WorkStage {
  id: number;
  name: string;
  nameAr?: string;
  description: string;
  order: number;
  color: string;
  defaultDuration: number;
  isQcStage: boolean;
  phase: string;
}

export interface DashboardStats {
  totalCases: number;
  activeCases: number;
  completedCases: number;
  overdueCases: number;
  totalClinics: number;
  totalDentists: number;
  totalPatients: number;
  revenue: number;
  pendingInvoices: number;
  lowStock: number;
}

export interface MonthlyData {
  month: string;
  monthIndex?: number;
  cases: number;
  revenue: number;
}

export interface StatusBreakdown {
  status: string;
  count: number;
  color: string;
}
