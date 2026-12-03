import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, type Schemas } from '@/api/client'

/** The balances and the order of the categories change together with the list. */
function useTransactionChange() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all(
      [['transactions'], ['accounts'], ['categories'], ['cards']].map(
        (queryKey) => queryClient.invalidateQueries({ queryKey }),
      ),
    )
}

export function useCreateTransaction() {
  const onSuccess = useTransactionChange()
  return useMutation({
    mutationFn: (body: Schemas['CreateTransactionRequest']) =>
      api.POST('/api/transactions', { body }),
    onSuccess,
  })
}

export function useUpdateTransaction(id: string) {
  const onSuccess = useTransactionChange()
  return useMutation({
    mutationFn: (body: Schemas['UpdateTransactionRequest']) =>
      api.PUT('/api/transactions/{id}', { params: { path: { id } }, body }),
    onSuccess,
  })
}

export function useDeleteTransaction(id: string) {
  const onSuccess = useTransactionChange()
  return useMutation({
    mutationFn: () =>
      api.DELETE('/api/transactions/{id}', { params: { path: { id } } }),
    onSuccess,
  })
}

export function useUndoTransfer() {
  const onSuccess = useTransactionChange()
  return useMutation({
    mutationFn: (id: string) =>
      api.DELETE('/api/transfers/{id}', { params: { path: { id } } }),
    onSuccess,
  })
}
