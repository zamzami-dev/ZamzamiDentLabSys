import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { clinicService } from '../services/clinicService'
import { toast } from 'react-toastify'

export const useClinics = (labId: number, search?: string) => {
  return useQuery({
    queryKey: ['clinics', labId, search],
    queryFn: () => clinicService.getList(labId, search),
  })
}

export const useClinic = (id: number) => {
  return useQuery({
    queryKey: ['clinic', id],
    queryFn: () => clinicService.getById(id),
    enabled: id > 0,
  })
}

export const useCreateClinic = () => {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: clinicService.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['clinics'] })
      toast.success('Clinic created successfully')
    },
  })
}