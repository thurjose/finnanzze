import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export function useAccounts() {
  return useQuery({
    queryKey: ['accounts'],
    queryFn: () => read(api.GET('/api/accounts')),
  })
}

export function useCategories() {
  return useQuery({
    queryKey: ['categories'],
    queryFn: () => read(api.GET('/api/categories')),
  })
}

export function useFrequentCategories() {
  return useQuery({
    queryKey: ['categories', 'frequent'],
    queryFn: () => read(api.GET('/api/categories/frequent')),
  })
}

export function useCreateTransaction() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: Schemas['CreateTransactionRequest']) =>
      api.POST('/api/transactions', { body }),
    // The balance and the order of the categories change together with the list
    onSuccess: () =>
      Promise.all(
        [['transactions'], ['accounts'], ['categories']].map((queryKey) =>
          queryClient.invalidateQueries({ queryKey }),
        ),
      ),
  })
}
