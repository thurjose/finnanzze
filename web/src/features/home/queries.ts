import { useQuery } from '@tanstack/react-query'
import { api, read } from '@/api/client'
import { currentDate } from '@/lib/format'

// Under "transactions", so every change to a transaction refreshes them too
export function useSummary() {
  return useQuery({
    queryKey: ['transactions', 'summary'],
    queryFn: () => read(api.GET('/api/summary')),
  })
}

/** The latest ones up to today, so future installments do not take the place of what happened. */
export function useRecentTransactions(count: number) {
  return useQuery({
    queryKey: ['transactions', 'recent', count],
    queryFn: () =>
      read(
        api.GET('/api/transactions', {
          params: { query: { To: currentDate(), PageSize: count } },
        }),
      ),
  })
}
