import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export type BankConnection = Schemas['BankConnectionResponse']
export type ExternalAccount = Schemas['ExternalAccountResponse']
export type SyncRun = Schemas['SyncRunResponse']

const queryKey = ['bank-connections']
const settingsKey = ['pluggy-settings']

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
      void queryClient.invalidateQueries({ queryKey: [...queryKey, saved.id] })
      void queryClient.invalidateQueries({ queryKey: ['accounts'] })
      void queryClient.invalidateQueries({ queryKey: ['transactions'] })
      void queryClient.invalidateQueries({ queryKey: ['cards'] })
      void queryClient.invalidateQueries({ queryKey: ['review'] })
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

/** After renewing the authorization in Meu Pluggy: the new item, which the next sync reconciles (D-061). */
export function useChangeItem(id: string) {
  return useConnectionChange((body: Schemas['ChangeItemRequest']) =>
    read(
      api.PUT('/api/bank-connections/{id}/item', {
        params: { path: { id } },
        body,
      }),
    ),
  )
}

/** The last syncs of a connection, read only when the user opens the history. */
export function useSyncRuns(id: string, enabled: boolean) {
  return useQuery({
    queryKey: [...queryKey, id, 'runs'],
    queryFn: () =>
      read(
        api.GET('/api/bank-connections/{id}/runs', {
          params: { path: { id } },
        }),
      ),
    enabled,
  })
}

/** Only the date the Client Secret ends; the secret itself stays on the server (D-054, D-113). */
export function usePluggySettings() {
  return useQuery({
    queryKey: settingsKey,
    queryFn: () => read(api.GET('/api/pluggy/settings')),
  })
}

export function useUpdatePluggySettings() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: Schemas['UpdatePluggySettingsRequest']) =>
      read(api.PUT('/api/pluggy/settings', { body })),
    onSuccess: (saved) => queryClient.setQueryData(settingsKey, saved),
  })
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
