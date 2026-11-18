import api from './api'
import { Invoice, InvoiceListItem } from '../types'

export const invoiceService = {
  getList: (labId: number, status?: string) =>
    api.get<InvoiceListItem[]>('/invoices', { params: { labId, status } }).then((res) => res.data),

  getById: (id: number) => api.get<Invoice>(`/invoices/${id}`).then((res) => res.data),

  create: (data: any) => api.post<number>('/invoices', data).then((res) => res.data),

  recordPayment: (data: any) => api.post<number>('/invoices/payments', data).then((res) => res.data),
}