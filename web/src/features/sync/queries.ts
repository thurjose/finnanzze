import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export type BankConnection = Schemas['BankConnectionResponse']
export type ExternalAccount = Schemas['ExternalAccountResponse']

const queryKey = ['bank-connections']

export function useBankConnections() {
  return useQuery({
    queryKey,
    queryFn: () => read(api.GET('/api/bank-connections')),
  })
}

/**
 * Every change answers with the connection as it is now. It goes straight into the list, and the accounts and
 * transactions are read again, because creating or linking an account imports its history.
 */
function useConnectionChange<T>(
  request: (variables: T) => Promise<BankConnection>,
) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSuccess: (saved) => {
      queryClient.setQueryData<Schemas['BankConnectionsResponse']>(
        queryKey,
        (current) =>
          current && {
            ...current,
            connections: current.connections.some(
              (item) => item.id === saved.id,
            )
              ? current.connections.map((item) =>
                  item.id === saved.id ? saved : item,
                )
              : [...current.connections, saved],
          },
      )
      void queryClient.invalidateQueries({ queryKey: ['accounts'] })
      void queryClient.invalidateQueries({ queryKey: ['transactions'] })
      void queryClient.invalidateQueries({ queryKey: ['cards'] })
    },
  })
}

export function useCreateConnection() {
  return useConnectionChange((body: Schemas['CreateBankConnectionRequest']) =>
    read(api.POST('/api/bank-connections', { body })),
  )
}

export function useUpdateConnection(id: string) {
  return useConnectionChange((body: Schemas['UpdateBankConnectionRequest']) =>
    read(
      api.PUT('/api/bank-connections/{id}', { params: { path: { id } }, body }),
    ),
  )
}

export function useSyncConnection() {
  return useConnectionChange((id: string) =>
    read(
      api.POST('/api/bank-connections/{id}/sync', { params: { path: { id } } }),
    ),
  )
}

/** externalId is the Pluggy account; accountId, with the link action, is the account of the app. */
export function useChooseAccount(connectionId: string) {
  return useConnectionChange(
    ({
      externalId,
      ...body
    }: Schemas['ChooseExternalAccountRequest'] & { externalId: string }) =>
      read(
        api.PUT('/api/bank-connections/{id}/accounts/{accountId}', {
          params: { path: { id: connectionId, accountId: externalId } },
          body,
        }),
      ),
  )
}

export function useDeleteConnection() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) =>
      api.DELETE('/api/bank-connections/{id}', { params: { path: { id } } }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}
