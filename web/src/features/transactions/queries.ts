import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, type Schemas } from '@/api/client'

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
