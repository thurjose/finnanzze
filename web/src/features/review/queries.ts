import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export type ReviewTransaction = Schemas['ReviewTransaction']

// Under "transactions", so editing or deleting a transaction anywhere also refreshes the review (D-114)
const queryKey = ['transactions', 'review']

export function useReview() {
  return useQuery({ queryKey, queryFn: () => read(api.GET('/api/review')) })
}

/** An answer to the review changes transactions, balances and bills, so all of them are read again. */
function useReviewAnswer<T>(request: (variables: T) => Promise<unknown>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSuccess: () =>
      Promise.all(
        [['transactions'], ['accounts'], ['categories'], ['cards']].map((key) =>
          queryClient.invalidateQueries({ queryKey: key }),
        ),
      ),
  })
}

export function useConfirmTransfer() {
  return useReviewAnswer((body: Schemas['TransferPairRequest']) =>
    api.POST('/api/review/transfers', { body }),
  )
}

export function useDismissTransfer() {
  return useReviewAnswer((body: Schemas['TransferPairRequest']) =>
    api.POST('/api/review/transfers/dismiss', { body }),
  )
}

export function useMerge() {
  return useReviewAnswer((body: Schemas['MergeRequest']) =>
    api.POST('/api/review/merges', { body }),
  )
}

export function useKeepWithoutMatch() {
  return useReviewAnswer((id: string) =>
    api.POST('/api/review/unmatched/{id}/keep', {
      params: { path: { id } },
    }),
  )
}
