import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

const queryKey = ['accounts']

export function useAccounts() {
  return useQuery({ queryKey, queryFn: () => read(api.GET('/api/accounts')) })
}

/** Creates without an id, and updates with one. */
export function useSaveAccount(id?: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: Schemas['CreateAccountRequest']) => {
      if (id) {
        const { name, openingBalance } = body
        await api.PUT('/api/accounts/{id}', {
          params: { path: { id } },
          body: { name, openingBalance },
        })
      } else {
        await api.POST('/api/accounts', { body })
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}

export function useDeleteAccount() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) =>
      api.DELETE('/api/accounts/{id}', { params: { path: { id } } }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}
