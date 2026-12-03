import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { api, read } from '@/api/client'
import { applyAppearance, type Preferences } from './appearance'

const queryKey = ['preferences']

/** Reads the saved choices and applies them, which brings here what was chosen on another device. */
export function usePreferences() {
  const preferences = useQuery({
    queryKey,
    queryFn: () => read(api.GET('/api/preferences')),
  })
  const { data } = preferences

  useEffect(() => {
    if (data) {
      applyAppearance(data)
    }
  }, [data])

  return preferences
}

/** Returns a function that changes some of the choices and saves all of them. */
export function useChangePreferences() {
  const queryClient = useQueryClient()
  const { mutate, error } = useMutation({
    mutationFn: (body: Preferences) => api.PUT('/api/preferences', { body }),
    // One save at a time and in order, so the last choice is the one that stays
    scope: { id: 'preferences' },
    // Returns to what the server has if it refuses
    onError: () => queryClient.invalidateQueries({ queryKey }),
  })

  function change(part: Partial<Preferences>) {
    // Starts from the latest choice, and not from the one on the screen, which fast clicks can leave behind
    const latest = queryClient.getQueryData<Preferences>(queryKey)
    if (!latest) {
      return
    }

    const next = { ...latest, ...part }
    void queryClient.cancelQueries({ queryKey })
    queryClient.setQueryData(queryKey, next)
    mutate(next)
  }

  return { change, error }
}
