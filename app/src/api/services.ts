import api from './client';
import type {
  CaseDto,
  CaseListDto,
  ClinicDto,
  ClinicPayload,
  CreateCasePayload,
  CreateUserPayload,
  DashboardReportDto,
  DentistDto,
  DentistPayload,
  InvoiceDto,
  InvoiceListDto,
  InvoicePayload,
  LabSettingsDto,
  LabSettingsPayload,
  LoginRequest,
  LoginResponse,
  MaterialDto,
  MaterialPayload,
  MovementPayload,
  InventoryMovementDto,
  PaginatedList,
  PatientDto,
  PatientPayload,
  PaymentListDto,
  PaymentPayload,
  PermissionGroupDto,
  ProductCategoryDto,
  ProductDto,
  ProductPayload,
  RevenueReportDto,
  RoleDto,
  RolePayload,
  StockAlertDto,
  SupplierLookupDto,
  TechnicianDto,
  TechnicianPayload,
  UpdateUserPayload,
  UserListDto,
  WorkStageDto,
  WorkStagePayload,
} from './types';

function data<T>(promise: Promise<{ data: T }>): Promise<T> {
  return promise.then((response) => response.data);
}

export const authService = {
  login: (payload: LoginRequest) => data(api.post<LoginResponse>('/Auth/login', payload)),
  changePassword: (payload: { userID: number; currentPassword: string; newPassword: string }) =>
    data(api.post<boolean>('/Auth/change-password', payload)),
};

export const casesService = {
  list: (labId: number, params: { status?: number; page?: number; pageSize?: number; search?: string } = {}) =>
    data(api.get<PaginatedList<CaseListDto>>('/Cases', { params: { labId, ...params } })),
  getById: (id: number) => data(api.get<CaseDto>(`/Cases/${id}`)),
  create: (payload: CreateCasePayload) => data(api.post<number>('/Cases', payload)),
  updateStatus: (id: number, status: number, remarks?: string) =>
    data(api.put<boolean>(`/Cases/${id}/status`, { status, remarks })),
  delete: (id: number) => data(api.delete<boolean>(`/Cases/${id}`)),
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
};

export const productsService = {
  list: (labId: number, search?: string) =>
    data(api.get<ProductDto[]>('/Products', { params: { labId, search } })),
  categories: (labId: number) =>
    data(api.get<ProductCategoryDto[]>('/Products/categories', { params: { labId } })),
  create: (payload: ProductPayload) => data(api.post<number>('/Products', payload)),
  update: (id: number, payload: ProductPayload) => data(api.put<boolean>(`/Products/${id}`, payload)),
  delete: (id: number) => data(api.delete<boolean>(`/Products/${id}`)),
};

export const inventoryService = {
  materials: (labId: number, lowStockOnly?: boolean) =>
    data(api.get<MaterialDto[]>('/Inventory/materials', { params: { labId, lowStockOnly } })),
  alerts: (labId: number) =>
    data(api.get<StockAlertDto[]>('/Inventory/alerts', { params: { labId } })),
  movements: (labId: number, materialId?: number) =>
    data(api.get<InventoryMovementDto[]>('/Inventory/movements', { params: { labId, materialId } })),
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
};

export const labsService = {
  current: () => data(api.get<LabSettingsDto>('/Labs/current')),
  updateCurrent: (payload: LabSettingsPayload) => data(api.put<boolean>('/Labs/current', payload)),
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
