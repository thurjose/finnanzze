import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export function useCards() {
  return useQuery({
    queryKey: ['cards'],
    queryFn: () => read(api.GET('/api/credit-cards')),
  })
}

export function useBills(accountId: string) {
  return useQuery({
    queryKey: ['cards', accountId, 'bills'],
    queryFn: () =>
      read(
        api.GET('/api/credit-cards/{accountId}/bills', {
          params: { path: { accountId } },
        }),
      ),
  })
}

export function useBillTransactions(billId: string) {
  return useQuery({
    queryKey: ['transactions', 'bill', billId],
    queryFn: () =>
      read(
        api.GET('/api/transactions', {
          params: { query: { BillId: billId, PageSize: 100 } },
        }),
      ),
  })
}

export function useInstallmentPurchases() {
  return useQuery({
    queryKey: ['cards', 'installments'],
    queryFn: () => read(api.GET('/api/installment-purchases')),
  })
}

/** A change in a card shows up in the bills, in the balances and in the list of transactions. */
function useCardChange() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all(
      [['cards'], ['accounts'], ['transactions'], ['categories']].map(
        (queryKey) => queryClient.invalidateQueries({ queryKey }),
      ),
    )
}

export function useSaveCard(accountId: string) {
  const onSuccess = useCardChange()
  return useMutation({
    mutationFn: (body: Schemas['SaveCreditCardRequest']) =>
      api.PUT('/api/credit-cards/{accountId}', {
        params: { path: { accountId } },
        body,
      }),
    onSuccess,
  })
}

export function usePayBill(billId: string) {
  const onSuccess = useCardChange()
  return useMutation({
    mutationFn: (body: Schemas['PayBillRequest']) =>
      api.POST('/api/bills/{billId}/payments', {
        params: { path: { billId } },
        body,
      }),
    onSuccess,
  })
}

export function useCreateInstallments() {
  const onSuccess = useCardChange()
  return useMutation({
    mutationFn: (body: Schemas['CreateInstallmentPurchaseRequest']) =>
      api.POST('/api/installment-purchases', { body }),
    onSuccess,
  })
}

export function useDeleteInstallments(id: string) {
  const onSuccess = useCardChange()
  return useMutation({
    mutationFn: (scope: Schemas['DeleteScope']) =>
      api.DELETE('/api/installment-purchases/{id}', {
        params: { path: { id }, query: { scope } },
      }),
    onSuccess,
  })
}
