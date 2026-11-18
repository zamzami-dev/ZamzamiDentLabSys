import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { inventoryService } from '../services/inventoryService'
import { toast } from 'react-toastify'

export const useMaterials = (labId: number, lowStockOnly?: boolean) => {
  return useQuery({
    queryKey: ['materials', labId, lowStockOnly],
    queryFn: () => inventoryService.getMaterials(labId, lowStockOnly),
  })
}

export const useStockAlerts = (labId: number) => {
  return useQuery({
    queryKey: ['stockAlerts', labId],
    queryFn: () => inventoryService.getAlerts(labId),
    refetchInterval: 2 * 60 * 1000, // Refresh every 2 minutes
  })
}

export const useCreateMaterial = () => {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: inventoryService.createMaterial,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['materials'] })
      toast.success('Material created successfully')
    },
  })
}