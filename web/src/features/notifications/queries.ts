import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, read, type Schemas } from '@/api/client'

export type Notice = Schemas['NotificationResponse']
export type Topic = Schemas['NotificationTopic']
export type TopicSetting = Schemas['TopicSettingResponse']

const noticesKey = ['notifications']
const settingsKey = ['notification-settings']

/** Asks again every few minutes, so a notice from the job shows up without reloading the page. */
export function useNotices() {
  return useQuery({
    queryKey: noticesKey,
    queryFn: () => read(api.GET('/api/notifications')),
    refetchInterval: 5 * 60 * 1000,
  })
}

export function useMarkAsRead() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id?: string) =>
      id
        ? api.POST('/api/notifications/{id}/read', {
            params: { path: { id } },
          })
        : api.POST('/api/notifications/read'),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: noticesKey }),
  })
}

export function useNotificationSettings() {
  return useQuery({
    queryKey: settingsKey,
    queryFn: () => read(api.GET('/api/notifications/settings')),
  })
}

export function useUpdateTopic() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ topic, ...body }: TopicSetting) =>
      read(
        api.PUT('/api/notifications/settings/{topic}', {
          params: { path: { topic } },
          body,
        }),
      ),
    onSuccess: (saved) =>
      queryClient.setQueryData<Schemas['NotificationSettingsResponse']>(
        settingsKey,
        (current) =>
          current && {
            ...current,
            topics: current.topics.map((item) =>
              item.topic === saved.topic ? saved : item,
            ),
          },
      ),
  })
}

export function useSendTest() {
  return useMutation({
    mutationFn: () => read(api.POST('/api/notifications/test')),
  })
}
