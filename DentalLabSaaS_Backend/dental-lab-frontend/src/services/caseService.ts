import api from './api'
import { Case, CaseListItem, DashboardData, PaginatedList } from '../types'

export const caseService = {
  getList: (params: { labId: number; status?: string; page?: number; pageSize?: number; search?: string }) =>
    api.get<PaginatedList<CaseListItem>>('/cases', { params }).then((res) => res.data),

  getById: (id: number) => api.get<Case>(`/cases/${id}`).then((res) => res.data),

  create: (data: any) => api.post<number>('/cases', data).then((res) => res.data),

  updateStatus: (id: number, status: string, remarks?: string) =>
    api.put<boolean>(`/cases/${id}/status`, { status, remarks }).then((res) => res.data),

  delete: (id: number) => api.delete<boolean>(`/cases/${id}`).then((res) => res.data),

  getDashboard: (labId: number) => api.get<DashboardData>(`/cases/dashboard/${labId}`).then((res) => res.data),
}

export const productService = {
  getList: (params: { labId: number; search?: string; categoryId?: number }) =>
    api.get('/products', { params }).then((res) => res.data),
}