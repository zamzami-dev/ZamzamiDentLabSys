import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { caseService } from '../services/caseService'
import { toast } from 'react-toastify'

export const useCases = (params: { labId: number; status?: string; page?: number; pageSize?: number; search?: string }) => {
  return useQuery({
    queryKey: ['cases', params],
    queryFn: () => caseService.getList(params),
  })
}

export const useCase = (id: number) => {
  return useQuery({
    queryKey: ['case', id],
    queryFn: () => caseService.getById(id),
    enabled: id > 0,
  })
}

export const useCreateCase = () => {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: caseService.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['cases'] })
      toast.success('Case created successfully')
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.title || 'Failed to create case')
    },
  })
}

export const useUpdateCaseStatus = () => {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, status, remarks }: { id: number; status: string; remarks?: string }) =>
      caseService.updateStatus(id, status, remarks),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['cases'] })
      queryClient.invalidateQueries({ queryKey: ['case'] })
      toast.success('Status updated successfully')
    },
  })
}

export const useDashboard = (labId: number) => {
  return useQuery({
    queryKey: ['dashboard', labId],
    queryFn: () => caseService.getDashboard(labId),
    refetchInterval: 5 * 60 * 1000, // Refresh every 5 minutes
  })
}