import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read } from '@/api/client'

export const sessionKey = ['session'] as const

export function useSession() {
  return useQuery({
    queryKey: sessionKey,
    queryFn: () => read(api.GET('/api/auth/session')),
  })
}

/** Forgets the data of the previous user and reads the session again, which also renews the antiforgery token. */
export function useSessionChange() {
  const queryClient = useQueryClient()
  return async () => {
    queryClient.removeQueries({
      predicate: (query) => query.queryKey[0] !== sessionKey[0],
    })
    await queryClient.invalidateQueries({ queryKey: sessionKey })
  }
}

export function useLogout() {
  const onSuccess = useSessionChange()
  return useMutation({
    mutationFn: () => api.POST('/api/auth/logout'),
    onSuccess,
  })
}
