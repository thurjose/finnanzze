import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'

/** What this browser can do about push notifications, apart from the server. */
export type PushState = 'unsupported' | 'denied' | 'off' | 'on'

const pushKey = ['push-subscription']

function isSupported() {
  return (
    'serviceWorker' in navigator &&
    'PushManager' in window &&
    'Notification' in window
  )
}

async function currentSubscription() {
  const registration = await navigator.serviceWorker.getRegistration()
  return (await registration?.pushManager.getSubscription()) ?? null
}

export function usePushState() {
  return useQuery({
    queryKey: pushKey,
    queryFn: async (): Promise<PushState> => {
      if (!isSupported()) {
        return 'unsupported'
      }
      if (Notification.permission === 'denied') {
        return 'denied'
      }
      return (await currentSubscription()) ? 'on' : 'off'
    },
  })
}

/** Turns the notifications of this device on with the public key of the server, or off. */
export function useTogglePush() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (publicKey: string | null) => {
      const existing = await currentSubscription()

      if (!publicKey) {
        if (existing) {
          await api.DELETE('/api/push-subscriptions', {
            body: { endpoint: existing.endpoint },
          })
          await existing.unsubscribe()
        }
        return
      }

      // In development the worker is not registered when the page opens, so it is registered here
      await navigator.serviceWorker.register('/sw.js')
      const registration = await navigator.serviceWorker.ready
      // Asks the permission of the browser: it only shows the question after a click
      const subscription = await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: fromBase64Url(publicKey),
      })
      const { endpoint, keys } = subscription.toJSON()
      await api.PUT('/api/push-subscriptions', {
        body: {
          endpoint: endpoint ?? '',
          p256dh: keys?.p256dh ?? '',
          auth: keys?.auth ?? '',
        },
      })
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: pushKey }),
  })
}

function fromBase64Url(value: string): Uint8Array<ArrayBuffer> {
  const base64 = value.replace(/-/g, '+').replace(/_/g, '/')
  return Uint8Array.from(atob(base64), (char) => char.charCodeAt(0))
}
