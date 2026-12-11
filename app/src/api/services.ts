import api from './client';
import type {
  AuditLogDto,
  AuditLogQuery,
  CaseDto,
  CaseEventDto,
  CaseListDto,
  CaseRequestAcceptResultDto,
  CaseRequestAttachmentDto,
  CaseRequestDto,
  CaseRequestListDto,
  CaseRequestPayload,
  ClinicDto,
  ClinicPayload,
  ClinicARReportDto,
  TechnicianPerformanceDto,
  CaseAgingReportDto,
  ArAgingReportDto,
  ReworkReportDto,
  QcReportDto,
  WorkloadReportDto,
  OpsKpiReportDto,
  ProfitabilityReportDto,
  ObligationsReportDto,
  InventoryUsageReportDto,
  ProcurementReportDto,
  CollectionsReportDto,
  CaseRequestsReportDto,
  CustodyReportDto,
  AuditReportDto,
  UserActivityReportDto,
  NotificationHealthReportDto,
  DataQualityReportDto,
  SalaryAccrualReportDto,
  WarrantyImpactReportDto,
  CreateCasePayload,
  CreateUserPayload,
  DashboardReportDto,
  DentistDto,
  DentistPayload,
  ExpenseDto,
  InvoiceDto,
  InvoiceListDto,
  InvoicePayload,
  LabSettingsDto,
  LabSettingsPayload,
  LoginRequest,
  LoginResponse,
  LookupItemDto,
  MaterialDto,
  MaterialPayload,
  MovementPayload,
  MyWorkItemDto,
  InventoryMovementDto,
  PaginatedList,
  PatientDto,
  PatientPayload,
  PaymentListDto,
  PaymentPayload,
  PermissionGroupDto,
  ProductCategoryDto,
  ProductCategoryPayload,
  ProductDto,
  ProductMaterialDto,
  ProductMaterialPayload,
  ProductPayload,
  ProductStageDto,
  SaveProductStageItem,
  RevenueReportDto,
  RoleDto,
  RolePayload,
  SalaryPaymentDto,
  SalaryEmployeeDto,
  ShadeDto,
  AddCaseStepPayload,
  AssignCaseStepPayload,
  ReorderCaseStepsPayload,
  StockAlertDto,
  SupplierDto,
  SupplierLookupDto,
  SupplierPayload,
  TechnicianBalanceDto,
  TechnicianDto,
  TechnicianPayload,
  TechnicianStatementDto,
  UpdateCaseStepPayload,
  UpdateCasePayload,
  UnitDto,
  UnitPayload,
  UpdateUserPayload,
  UserListDto,
  VoucherDto,
  WorkStageDto,
  WorkStagePayload,
  CashAccountDto,
  CashTransactionDto,
  CashSummaryDto,
  CreateCashAccountPayload,
  CreateTransferPayload,
  TransferGroupDto,
  UpdateCashAccountCommandData,
  ExpenseCategoryDto,
  PurchaseListItemDto,
  PurchaseDetailDto,
  PurchasePaymentDto,
  SupplierStatementDto,
  CustodyDto,
  CustodyEmployeeDto,
  BalanceSummaryDto,
  ClinicBalanceDto,
  SupplierBalanceDto,
  CashBalanceDto,
  CustodyBalanceDto,
  SalaryBalanceDto,
  BalancesOverviewDto,
  CaseTypeDto,
  CaseTypePayload,
  TechnicianPricingPolicyDto,
  TechnicianPricingPolicyPayload,
  CaseWageSummaryDto,
  PricingPreviewDto,
  PricingPreviewRequest,
  NotificationDto,
  NotificationPreferenceDto,
  NotificationPreferencePayload,
  NotificationRuleDto,
  NotificationRuleMetaDto,
  NotificationRulePayload,
  BackupFileDto,
  BackupResultDto,
} from './types';

function data<T>(promise: Promise<{ data: T }>): Promise<T> {
  return promise.then((response) => response.data);
}

export const authService = {
  login: (payload: LoginRequest) => data(api.post<LoginResponse>('/Auth/login', payload)),
  refresh: (refreshToken: string) =>
    data(api.post<LoginResponse>('/Auth/refresh', { refreshToken })),
  logout: (refreshToken: string) =>
    data(api.post<boolean>('/Auth/logout', { refreshToken })),
  changePassword: (payload: { userID: number; currentPassword: string; newPassword: string }) =>
    data(api.post<boolean>('/Auth/change-password', payload)),
};

export const auditLogsService = {
  list: (params: AuditLogQuery = {}) =>
    data(api.get<PaginatedList<AuditLogDto>>('/AuditLogs', {
      params: {
        ...params,
        action: params.action || undefined,
      },
    })),
  getById: (id: number) => data(api.get<AuditLogDto>(`/AuditLogs/${id}`)),
};

export const casesService = {
  list: (labId: number, params: { status?: number; page?: number; pageSize?: number; search?: string } = {}) =>
    data(api.get<PaginatedList<CaseListDto>>('/Cases', { params: { labId, ...params } })),
  getById: (id: number) => data(api.get<CaseDto>(`/Cases/${id}`)),
  create: (payload: CreateCasePayload) => data(api.post<number>('/Cases', payload)),
  update: (id: number, payload: UpdateCasePayload) =>
    data(api.put<boolean>(`/Cases/${id}`, payload)),
  updateStatus: (id: number, status: number, remarks?: string) =>
    data(api.put<boolean>(`/Cases/${id}/status`, { status, remarks })),
  updateStep: (caseId: number, stepId: number, payload: UpdateCaseStepPayload) =>
    data(api.put<boolean>(`/Cases/${caseId}/steps/${stepId}`, payload)),
  myWork: (tab?: string) =>
    data(api.get<MyWorkItemDto[]>('/Cases/my-work', { params: tab ? { tab } : undefined })),
  events: (caseId: number) => data(api.get<CaseEventDto[]>(`/Cases/${caseId}/events`)),
  claimStep: (caseId: number, stepId: number) =>
    data(api.post<boolean>(`/Cases/${caseId}/steps/${stepId}/claim`)),
  assignStep: (caseId: number, stepId: number, payload: AssignCaseStepPayload) =>
    data(api.post<boolean>(`/Cases/${caseId}/steps/${stepId}/assign`, payload)),
  addStep: (caseId: number, payload: AddCaseStepPayload) =>
    data(api.post<boolean>(`/Cases/${caseId}/steps`, payload)),
  deleteStep: (caseId: number, stepId: number) =>
    data(api.delete<boolean>(`/Cases/${caseId}/steps/${stepId}`)),
  reorderSteps: (caseId: number, payload: ReorderCaseStepsPayload) =>
    data(api.put<boolean>(`/Cases/${caseId}/steps/order`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Cases/${id}`)),
};

export const caseRequestsService = {
  list: (params: { status?: number; search?: string; page?: number; pageSize?: number } = {}) =>
    data(api.get<PaginatedList<CaseRequestListDto>>('/CaseRequests', { params })),
  getById: (id: number) => data(api.get<CaseRequestDto>(`/CaseRequests/${id}`)),
  create: (payload: CaseRequestPayload) => data(api.post<number>('/CaseRequests', payload)),
  update: (id: number, payload: CaseRequestPayload) =>
    data(api.put<boolean>(`/CaseRequests/${id}`, payload)),
  accept: (id: number) => data(api.post<CaseRequestAcceptResultDto>(`/CaseRequests/${id}/accept`)),
  reject: (id: number, reason: string) =>
    data(api.post<boolean>(`/CaseRequests/${id}/reject`, { reason })),
  cancel: (id: number) => data(api.post<boolean>(`/CaseRequests/${id}/cancel`)),
  uploadAttachment: (id: number, file: File) => {
    const formData = new FormData();
    formData.append('file', file);
    return data(api.post<CaseRequestAttachmentDto>(`/CaseRequests/${id}/attachments`, formData));
  },
  deleteAttachment: (id: number, attachmentId: number) =>
    data(api.delete<boolean>(`/CaseRequests/${id}/attachments/${attachmentId}`)),
};

export const lookupsService = {
  shades: () => data(api.get<ShadeDto[]>('/lookups/shades')),
  priorities: () => data(api.get<LookupItemDto[]>('/lookups/priorities')),
  impressionTypes: () => data(api.get<string[]>('/lookups/impression-types')),
};

export const clinicsService = {
  list: (labId: number, search?: string) =>
    data(api.get<ClinicDto[]>('/Clinics', { params: { labId, search } })),
  getById: (id: number) => data(api.get<ClinicDto>(`/Clinics/${id}`)),
  create: (payload: ClinicPayload) => data(api.post<number>('/Clinics', payload)),
  update: (id: number, payload: ClinicPayload) => data(api.put<boolean>(`/Clinics/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Clinics/${id}`)),
};

export const dentistsService = {
  list: (labId: number, search?: string) =>
    data(api.get<DentistDto[]>('/Dentists', { params: { labId, search } })),
  create: (payload: DentistPayload) => data(api.post<number>('/Dentists', payload)),
  update: (id: number, payload: DentistPayload) => data(api.put<boolean>(`/Dentists/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Dentists/${id}`)),
};

export const patientsService = {
  list: (labId: number, search?: string) =>
    data(api.get<PatientDto[]>('/Patients', { params: { labId, search } })),
  create: (payload: PatientPayload) => data(api.post<number>('/Patients', payload)),
  update: (id: number, payload: PatientPayload) => data(api.put<boolean>(`/Patients/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Patients/${id}`)),
};

export const techniciansService = {
  list: (labId: number, search?: string) =>
    data(api.get<TechnicianDto[]>('/Technicians', { params: { labId, search } })),
  create: (payload: TechnicianPayload) => data(api.post<number>('/Technicians', payload)),
  update: (id: number, payload: TechnicianPayload) => data(api.put<boolean>(`/Technicians/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Technicians/${id}`)),
  balances: (labId: number) =>
    data(api.get<TechnicianBalanceDto[]>('/Technicians/balances', { params: { labId } })),
  statement: (technicianId: number, labId: number, from?: string, to?: string) =>
    data(
      api.get<TechnicianStatementDto>(`/Technicians/${technicianId}/statement`, {
        params: { labId, from: from || undefined, to: to || undefined },
      }),
    ),
};

export const productsService = {
  list: (labId: number, search?: string, categoryId?: number) =>
    data(api.get<ProductDto[]>('/Products', { params: { labId, search, categoryId } })),
  categories: (labId: number) =>
    data(api.get<ProductCategoryDto[]>('/Products/categories', { params: { labId } })),
  createCategory: (payload: ProductCategoryPayload) =>
    data(api.post<number>('/Products/categories', payload)),
  updateCategory: (id: number, payload: ProductCategoryPayload) =>
    data(api.put<boolean>(`/Products/categories/${id}`, payload)),
  deleteCategory: (id: number) => data(api.delete<boolean>(`/Products/categories/${id}`)),
  bom: (productId: number) => data(api.get<ProductMaterialDto[]>(`/Products/${productId}/materials`)),
  stages: (productId: number) => data(api.get<ProductStageDto[]>(`/Products/${productId}/stages`)),
  saveStages: (productId: number, stages: SaveProductStageItem[]) =>
    data(api.put<boolean>(`/Products/${productId}/stages`, stages)),
  addBomLine: (productId: number, payload: ProductMaterialPayload) =>
    data(api.post<number>(`/Products/${productId}/materials`, payload)),
  updateBomLine: (productId: number, lineId: number, payload: ProductMaterialPayload) =>
    data(api.put<boolean>(`/Products/${productId}/materials/${lineId}`, payload)),
  deleteBomLine: (productId: number, lineId: number) =>
    data(api.delete<boolean>(`/Products/${productId}/materials/${lineId}`)),
  create: (payload: ProductPayload) => data(api.post<number>('/Products', payload)),
  update: (id: number, payload: ProductPayload) => data(api.put<boolean>(`/Products/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Products/${id}`)),
};

export const unitsService = {
  list: (labId: number, activeOnly = false) =>
    data(api.get<UnitDto[]>('/Units', { params: { labId, activeOnly } })),
  create: (payload: UnitPayload) => data(api.post<number>('/Units', payload)),
  update: (id: number, payload: UnitPayload) => data(api.put<boolean>(`/Units/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Units/${id}`)),
};

export const suppliersService = {
  list: (labId: number, search?: string, activeOnly = false) =>
    data(api.get<SupplierDto[]>('/Suppliers', { params: { labId, search, activeOnly } })),
  getById: (id: number) => data(api.get<SupplierDto>(`/Suppliers/${id}`)),
  create: (payload: SupplierPayload) => data(api.post<number>('/Suppliers', payload)),
  update: (id: number, payload: SupplierPayload) => data(api.put<boolean>(`/Suppliers/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Suppliers/${id}`)),
  statement: (id: number) => data(api.get<SupplierStatementDto>(`/Suppliers/${id}/statement`)),
};

export const purchasesService = {
  list: (labId: number, params: { supplierId?: number; status?: string; from?: string; to?: string; search?: string; page?: number; pageSize?: number } = {}) =>
    data(api.get<PurchaseListItemDto[]>('/Purchases', { params: { labId, ...params } })),
  getById: (id: number) => data(api.get<PurchaseDetailDto>(`/Purchases/${id}`)),
  create: (payload: {
    labID: number;
    supplierID: number;
    purchaseDate: string;
    dueDate?: string;
    invoiceNumber?: string;
    taxAmount: number;
    notes?: string;
    items: { materialID: number; qty: number; unitCost: number }[];
  }) => data(api.post<number>('/Purchases', payload)),
  update: (id: number, payload: {
    supplierID: number;
    purchaseDate: string;
    dueDate?: string;
    invoiceNumber?: string;
    taxAmount: number;
    notes?: string;
    items: { materialID: number; qty: number; unitCost: number }[];
  }) => data(api.put<boolean>(`/Purchases/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Purchases/${id}`)),
  receive: (id: number) => data(api.post<boolean>(`/Purchases/${id}/receive`)),
  cancel: (id: number) => data(api.post<boolean>(`/Purchases/${id}/cancel`)),
  payments: (id: number) => data(api.get<PurchasePaymentDto[]>(`/Purchases/${id}/payments`)),
  addPayment: (id: number, payload: { amount: number; method: number; reference?: string; cashAccountID: number; paymentDate: string }) =>
    data(api.post<number>(`/Purchases/${id}/payments`, payload)),
  deletePayment: (id: number, paymentId: number) =>
    data(api.delete<boolean>(`/Purchases/${id}/payments/${paymentId}`)),
};

export const inventoryService = {
  materials: (labId: number, lowStockOnly?: boolean) =>
    data(api.get<MaterialDto[]>('/Inventory/materials', { params: { labId, lowStockOnly } })),
  alerts: (labId: number) =>
    data(api.get<StockAlertDto[]>('/Inventory/alerts', { params: { labId } })),
  movements: (
    labId: number,
    params: {
      materialId?: number;
      movementType?: number;
      from?: string;
      to?: string;
      search?: string;
      page?: number;
      pageSize?: number;
    } = {},
  ) =>
    data(
      api.get<PaginatedList<InventoryMovementDto>>('/Inventory/movements', {
        params: { labId, ...params },
      }),
    ),
  suppliers: (labId: number) =>
    data(api.get<SupplierLookupDto[]>('/Inventory/suppliers', { params: { labId } })),
  createMaterial: (payload: MaterialPayload) =>
    data(api.post<number>('/Inventory/materials', payload)),
  updateMaterial: (id: number, payload: MaterialPayload) =>
    data(api.put<boolean>(`/Inventory/materials/${id}`, payload)),
  deleteMaterial: (id: number) => data(api.delete<boolean>(`/Inventory/materials/${id}`)),
  recordMovement: (payload: MovementPayload) => data(api.post<number>('/Inventory/movements', payload)),
};

export const invoicesService = {
  list: (labId: number, status?: number) =>
    data(api.get<InvoiceListDto[]>('/Invoices', { params: { labId, status } })),
  getById: (id: number) => data(api.get<InvoiceDto>(`/Invoices/${id}`)),
  create: (payload: InvoicePayload) => data(api.post<number>('/Invoices', payload)),
  recordPayment: (payload: PaymentPayload) => data(api.post<number>('/Invoices/payments', payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Invoices/${id}`)),
};

export const paymentsService = {
  list: (labId: number, invoiceId?: number, search?: string) =>
    data(api.get<PaymentListDto[]>('/Payments', { params: { labId, invoiceId, search } })),
};

export const cashService = {
  accounts: (labId: number, activeOnly = false) =>
    data(api.get<CashAccountDto[]>('/Cash/accounts', { params: { labId, activeOnly } })),
  createAccount: (payload: CreateCashAccountPayload) =>
    data(api.post<number>('/Cash/accounts', payload)),
  updateAccount: (id: number, payload: UpdateCashAccountCommandData) =>
    data(api.put<boolean>(`/Cash/accounts/${id}`, payload)),
  deleteAccount: (id: number) => data(api.delete<boolean>(`/Cash/accounts/${id}`)),
  transactions: (labId: number, params: {
    accountId?: number;
    category?: string;
    from?: string;
    to?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  } = {}) =>
    data(api.get<PaginatedList<CashTransactionDto>>('/Cash/transactions', { params: { labId, ...params } })),
  createTransfer: (payload: CreateTransferPayload) =>
    data(api.post<TransferGroupDto>('/Cash/transfers', payload)),
  summary: (labId: number) => data(api.get<CashSummaryDto>('/Cash/summary', { params: { labId } })),
};

export const expensesService = {
  list: (labId: number, params: { categoryId?: number; search?: string; page?: number; pageSize?: number } = {}) =>
    data(api.get<ExpenseDto[]>('/Expenses', { params: { labId, ...params } })),
  getById: (id: number) => data(api.get<ExpenseDto>(`/Expenses/${id}`)),
  categories: (labId: number) =>
    data(api.get<ExpenseCategoryDto[]>('/Expenses/categories', { params: { labId } })),
  create: (payload: {
    reference: string;
    amount: number;
    expenseCategoryID: number;
    supplierID?: number;
    labId: number;
    cashAccountID: number;
    notes?: string;
    expenseDate: string;
  }) => data(api.post<number>('/Expenses', payload)),
  update: (id: number, payload: {
    labID: number;
    reference: string;
    amount: number;
    expenseCategoryID: number;
    supplierID?: number;
    cashAccountID: number;
    notes?: string;
    expenseDate: string;
  }) => data(api.put<boolean>(`/Expenses/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Expenses/${id}`)),
  cancel: (expenseID: number) => data(api.post<boolean>(`/Expenses/${expenseID}/cancel`)),
  createCategory: (payload: { name: string; nameAr?: string | null; type: number; defaultAmount: number; isActive: boolean }) =>
    data(api.post<number>('/Expenses/categories', payload)),
  updateCategory: (id: number, payload: { name: string; nameAr?: string | null; type: number; defaultAmount: number; isActive: boolean }) =>
    data(api.put<boolean>(`/Expenses/categories/${id}`, payload)),
  deleteCategory: (id: number) => data(api.delete<boolean>(`/Expenses/categories/${id}`)),
};

export const salariesService = {
  list: (labId: number, params: { employeeId?: number; periodYear?: number; periodMonth?: number; status?: string; search?: string; page?: number; pageSize?: number } = {}) =>
    data(api.get<SalaryPaymentDto[]>('/Salaries', { params: { labId, ...params } })),
  create: (payload: {
    labID: number;
    employeeID: number;
    employeeType: number;
    paymentType: number;
    periodYear: number;
    periodMonth: number;
    basicSalary: number;
    allowances: number;
    deductions: number;
    netAmount: number;
    paymentDate: string;
    cashAccountID: number;
    notes?: string;
  }) => data(api.post<number>('/Salaries', payload)),
  employees: (labId: number) =>
    data(api.get<SalaryEmployeeDto[]>('/Salaries/employees', { params: { labId } })),
  generate: (year: number, month: number) =>
    data(api.post<number>('/Salaries/generate', { year, month })),
  update: (salaryPaymentID: number, payload: { allowances: number; deductions: number }) =>
    data(api.put<boolean>(`/Salaries/${salaryPaymentID}`, payload)),
  pay: (salaryPaymentID: number, payload: { cashAccountID: number; paymentDate?: string }) =>
    data(api.post<boolean>(`/Salaries/${salaryPaymentID}/pay`, payload)),
  cancel: (salaryPaymentID: number) => data(api.post<boolean>(`/Salaries/${salaryPaymentID}/cancel`)),
};

export const vouchersService = {
  list: (labId: number, params: { type?: string; status?: string; search?: string; page?: number; pageSize?: number } = {}) =>
    data(api.get<VoucherDto[]>('/Vouchers', { params: { labId, ...params } })),
  getById: (voucherID: number) => data(api.get<VoucherDto>(`/Vouchers/${voucherID}`)),
  create: (payload: {
    labID: number;
    type: string;
    amount: number;
    reference?: string;
    description?: string;
    notes?: string;
    cashAccountID: number;
    voucherDate: string;
    partyType?: string;
    partyName?: string;
  }) => data(api.post<number>('/Vouchers', payload)),
  update: (voucherID: number, payload: {
    type: string;
    amount: number;
    reference?: string;
    description?: string;
    notes?: string;
    cashAccountID: number;
    voucherDate: string;
    partyType?: string;
    partyName?: string;
  }) => data(api.put<boolean>(`/Vouchers/${voucherID}`, payload)),
  delete: (voucherID: number) => data(api.delete<boolean>(`/Vouchers/${voucherID}`)),
  post: (voucherID: number) => data(api.post<boolean>(`/Vouchers/${voucherID}/post`)),
  cancel: (voucherID: number) => data(api.post<boolean>(`/Vouchers/${voucherID}/cancel`)),
};

export const workStagesService = {
  list: (labId: number) => data(api.get<WorkStageDto[]>('/WorkStages', { params: { labId } })),
  create: (payload: WorkStagePayload) => data(api.post<number>('/WorkStages', payload)),
  update: (id: number, payload: WorkStagePayload) => data(api.put<boolean>(`/WorkStages/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/WorkStages/${id}`)),
};

export const reportsService = {
  dashboard: (labId: number) => data(api.get<DashboardReportDto>(`/Reports/dashboard/${labId}`)),
  revenue: (labId: number, from: string, to: string, groupBy = 'month') =>
    data(api.get<RevenueReportDto[]>(`/Reports/revenue/${labId}`, { params: { from, to, groupBy } })),
  clinicAR: (labId: number) =>
    data(api.get<ClinicARReportDto[]>(`/Reports/clinic-ar/${labId}`)),
  technicianPerformance: (labId: number) =>
    data(api.get<TechnicianPerformanceDto[]>(`/Reports/technician-performance/${labId}`)),
  caseAging: (
    labId: number,
    params: {
      from?: string;
      to?: string;
      clinicId?: number;
      technicianId?: number;
      status?: string;
      overdueOnly?: boolean;
    } = {},
  ) => data(api.get<CaseAgingReportDto>(`/Reports/case-aging/${labId}`, { params })),
  arAging: (labId: number, asOf?: string) =>
    data(api.get<ArAgingReportDto>(`/Reports/ar-aging/${labId}`, { params: { asOf } })),
  rework: (
    labId: number,
    params: {
      from?: string;
      to?: string;
      clinicId?: number;
      technicianId?: number;
      reason?: string;
      groupBy?: string;
    } = {},
  ) => data(api.get<ReworkReportDto>(`/Reports/rework/${labId}`, { params })),
  qc: (
    labId: number,
    params: { from?: string; to?: string; technicianId?: number; groupBy?: string } = {},
  ) => data(api.get<QcReportDto>(`/Reports/qc/${labId}`, { params })),
  workload: (labId: number, asOf?: string) =>
    data(api.get<WorkloadReportDto>(`/Reports/workload/${labId}`, { params: { asOf } })),
  opsKpi: (labId: number, params: { from?: string; to?: string; groupBy?: string } = {}) =>
    data(api.get<OpsKpiReportDto>(`/Reports/ops-kpi/${labId}`, { params })),
  profitability: (
    labId: number,
    params: { from?: string; to?: string; groupBy?: string } = {},
  ) => data(api.get<ProfitabilityReportDto>(`/Reports/profitability/${labId}`, { params })),
  obligations: (labId: number, asOf?: string) =>
    data(api.get<ObligationsReportDto>(`/Reports/obligations/${labId}`, { params: { asOf } })),
  inventoryUsage: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<InventoryUsageReportDto>(`/Reports/inventory-usage/${labId}`, { params })),
  procurement: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<ProcurementReportDto>(`/Reports/procurement/${labId}`, { params })),
  collections: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<CollectionsReportDto>(`/Reports/collections/${labId}`, { params })),
  caseRequests: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<CaseRequestsReportDto>(`/Reports/case-requests/${labId}`, { params })),
  custody: (labId: number, asOf?: string) =>
    data(api.get<CustodyReportDto>(`/Reports/custody/${labId}`, { params: { asOf } })),
  audit: (
    labId: number,
    params: {
      from?: string;
      to?: string;
      table?: string;
      action?: string;
      userId?: number;
      search?: string;
    } = {},
  ) => data(api.get<AuditReportDto>(`/Reports/audit/${labId}`, { params })),
  userActivity: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<UserActivityReportDto>(`/Reports/user-activity/${labId}`, { params })),
  notificationHealth: (labId: number) =>
    data(api.get<NotificationHealthReportDto>(`/Reports/notification-health/${labId}`)),
  dataQuality: (labId: number) =>
    data(api.get<DataQualityReportDto>(`/Reports/data-quality/${labId}`)),
  salaryAccrual: (labId: number, params: { year?: number; month?: number } = {}) =>
    data(api.get<SalaryAccrualReportDto>(`/Reports/salary-accrual/${labId}`, { params })),
  warrantyImpact: (labId: number, params: { from?: string; to?: string } = {}) =>
    data(api.get<WarrantyImpactReportDto>(`/Reports/warranty-impact/${labId}`, { params })),
};

export const custodyService = {
  list: (
    labId: number,
    params: { status?: string; employeeId?: number; search?: string; page?: number; pageSize?: number } = {},
  ) =>
    data(api.get<CustodyDto[]>('/Custody', { params: { labId, ...params } })),
  getById: (id: number) => data(api.get<CustodyDto>(`/Custody/${id}`)),
  employees: (labId: number) =>
    data(api.get<CustodyEmployeeDto[]>('/Custody/employees', { params: { labId } })),
  create: (payload: {
    labID: number;
    employeeID?: number;
    amount: number;
    purpose?: string;
    cashAccountID: number;
    custodyDate: string;
    notes?: string;
  }) => data(api.post<number>('/Custody', payload)),
  settle: (id: number, payload: {
    amountSpent: number;
    amountReturned: number;
    expenseCategoryID?: number;
    cashAccountID?: number;
    settlementDate: string;
    notes?: string;
  }) => data(api.post<number>(`/Custody/${id}/settlements`, payload)),
  cancel: (id: number) => data(api.post<boolean>(`/Custody/${id}/cancel`)),
};

export const balancesService = {
  summary: (labId: number) => data(api.get<BalanceSummaryDto>('/Balances/summary', { params: { labId } })),
  clinics: (labId: number) => data(api.get<ClinicBalanceDto[]>('/Balances/clinics', { params: { labId } })),
  suppliers: (labId: number) => data(api.get<SupplierBalanceDto[]>('/Balances/suppliers', { params: { labId } })),
  cash: (labId: number) => data(api.get<CashBalanceDto[]>('/Balances/cash', { params: { labId } })),
  custody: (labId: number) => data(api.get<CustodyBalanceDto[]>('/Balances/custody', { params: { labId } })),
  salaries: (labId: number) => data(api.get<SalaryBalanceDto[]>('/Balances/salaries', { params: { labId } })),
  overview: (labId: number) => data(api.get<BalancesOverviewDto>('/Balances/overview', { params: { labId } })),
};

export const pricingService = {
  caseTypes: (labId: number, includeInactive = false) =>
    data(api.get<CaseTypeDto[]>('/CaseTypes', { params: { labId, includeInactive } })),
  createCaseType: (payload: CaseTypePayload) => data(api.post<number>('/CaseTypes', payload)),
  updateCaseType: (id: number, payload: CaseTypePayload) =>
    data(api.put<boolean>(`/CaseTypes/${id}`, payload)),
  deleteCaseType: (id: number) => data(api.delete<boolean>(`/CaseTypes/${id}`)),
  policies: (labId: number, params: { technicianId?: number; productCategoryId?: number; productId?: number; stageTypeId?: number; includeInactive?: boolean } = {}) =>
    data(api.get<TechnicianPricingPolicyDto[]>('/Pricing/policies', { params: { labId, ...params } })),
  createPolicy: (payload: TechnicianPricingPolicyPayload) =>
    data(api.post<number>('/Pricing/policies', payload)),
  updatePolicy: (id: number, payload: TechnicianPricingPolicyPayload) =>
    data(api.put<boolean>(`/Pricing/policies/${id}`, payload)),
  deletePolicy: (id: number) => data(api.delete<boolean>(`/Pricing/policies/${id}`)),
  preview: (payload: PricingPreviewRequest) =>
    data(api.post<PricingPreviewDto>('/Pricing/preview', payload)),
  caseWages: (caseId: number) =>
    data(api.get<CaseWageSummaryDto>(`/Pricing/cases/${caseId}/wages`)),
};

export const notificationsService = {
  list: (params: { unreadOnly?: boolean; take?: number } = {}) =>
    data(api.get<NotificationDto[]>('/Notifications', { params })),
  unreadCount: () => data(api.get<number>('/Notifications/unread-count')),
  markRead: (id: number) => data(api.post<boolean>(`/Notifications/${id}/read`)),
  markAllRead: () => data(api.post<number>('/Notifications/read-all')),
  sendTest: () => data(api.post<boolean>('/Notifications/test')),
  preferences: () => data(api.get<NotificationPreferenceDto[]>('/Notifications/preferences')),
  updatePreferences: (items: NotificationPreferencePayload[]) =>
    data(api.put<NotificationPreferenceDto[]>('/Notifications/preferences', items)),
};

export const notificationRulesService = {
  list: () => data(api.get<NotificationRuleDto[]>('/NotificationRules')),
  meta: () => data(api.get<NotificationRuleMetaDto>('/NotificationRules/meta')),
  create: (payload: NotificationRulePayload) =>
    data(api.post<number>('/NotificationRules', payload)),
  update: (id: number, payload: NotificationRulePayload) =>
    data(api.put<boolean>(`/NotificationRules/${id}`, payload)),
  remove: (id: number) => data(api.delete<boolean>(`/NotificationRules/${id}`)),
};

export const backupsService = {
  list: () => data(api.get<BackupFileDto[]>('/Backups')),
  run: (label?: string) => data(api.post<BackupResultDto>('/Backups/run', null, { params: { label } })),
  remove: (fileName: string) => data(api.delete<boolean>(`/Backups/${encodeURIComponent(fileName)}`)),
};

export const labsService = {
  current: () => data(api.get<LabSettingsDto>('/Labs/current')),
  updateCurrent: (payload: LabSettingsPayload) => data(api.put<boolean>('/Labs/current', payload)),
  uploadLogo: (file: File) => {
    const form = new FormData();
    form.append('file', file);
    return data(api.post<LabSettingsDto>('/Labs/current/logo', form));
  },
  deleteLogo: () => data(api.delete<LabSettingsDto>('/Labs/current/logo')),
};

export const usersService = {
  list: (search?: string) => data(api.get<UserListDto[]>('/Users', { params: { search } })),
  create: (payload: CreateUserPayload) => data(api.post<number>('/Users', payload)),
  update: (id: number, payload: UpdateUserPayload) => data(api.put<boolean>(`/Users/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Users/${id}`)),
};

export const rolesService = {
  list: () => data(api.get<RoleDto[]>('/Roles')),
  create: (payload: RolePayload) => data(api.post<number>('/Roles', payload)),
  update: (id: number, payload: RolePayload) => data(api.put<boolean>(`/Roles/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Roles/${id}`)),
};

export const permissionsService = {
  catalog: () => data(api.get<PermissionGroupDto[]>('/Permissions')),
};
