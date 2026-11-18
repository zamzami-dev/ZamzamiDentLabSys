import api from './api'
import { DashboardData, RevenueReport, TechnicianPerformance } from '../types'

export const reportService = {
  getDashboard: (labId: number) =>
    api.get<DashboardData>(`/reports/dashboard/${labId}`).then((res) => res.data),

  getRevenue: (labId: number, from: string, to: string, groupBy?: string) =>
    api.get<RevenueReport[]>(`/reports/revenue/${labId}`, { params: { from, to, groupBy } }).then((res) => res.data),

  getTechnicianPerformance: (labId: number) =>
    api.get<TechnicianPerformance[]>(`/reports/technician-performance/${labId}`).then((res) => res.data),
}