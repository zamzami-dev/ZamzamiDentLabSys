import api from './api'
import { Material, StockAlert } from '../types'

export const inventoryService = {
  getMaterials: (labId: number, lowStockOnly?: boolean) =>
    api.get<Material[]>('/inventory/materials', { params: { labId, lowStockOnly } }).then((res) => res.data),

  getAlerts: (labId: number) =>
    api.get<StockAlert[]>('/inventory/alerts', { params: { labId } }).then((res) => res.data),

  createMaterial: (data: any) => api.post<number>('/inventory/materials', data).then((res) => res.data),

  recordMovement: (data: any) => api.post<number>('/inventory/movements', data).then((res) => res.data),
}