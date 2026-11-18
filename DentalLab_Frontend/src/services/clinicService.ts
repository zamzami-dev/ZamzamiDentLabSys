import api from './api'
import { Clinic, PaginatedList } from '../types'

export const clinicService = {
  getList: (labId: number, search?: string) =>
    api.get<Clinic[]>('/clinics', { params: { labId, search } }).then((res) => res.data),

  getById: (id: number) => api.get<Clinic>(`/clinics/${id}`).then((res) => res.data),

  create: (data: any) => api.post<number>('/clinics', data).then((res) => res.data),

  update: (id: number, data: any) => api.put<boolean>(`/clinics/${id}`, data).then((res) => res.data),
}