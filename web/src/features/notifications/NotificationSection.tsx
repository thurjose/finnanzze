import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { errorKey } from '@/api/client'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { usePushState, useTogglePush } from './push'
import {
  useNotificationSettings,
  useSendTest,
  useUpdateTopic,
  type TopicSetting,
} from './queries'

/** Notice × channel, everything can be turned off, and the important notices ask first (D-072). */
export function NotificationSection() {
  const { t } = useTranslation()
  const settings = useNotificationSettings()
  const update = useUpdateTopic()
  const [turningOff, setTurningOff] = useState<TopicSetting | null>(null)

  if (settings.isPending) {
    return (
      <div role="status" aria-label={t('common.loading')}>
        <Skeleton className="h-64" />
      </div>
    )
  }

  if (settings.isError) {
    return (
      <p role="alert" className="text-destructive">
        {t(errorKey(settings.error))}
      </p>
    )
  }

  const { pushAvailable, emailAvailable, pushPublicKey, topics } = settings.data

  function change(setting: TopicSetting) {
    // Every notice of the MVP is critical, so turning any of them off asks first
    if (!setting.isEnabled) {
      setTurningOff(setting)
    } else {
      update.mutate(setting)
    }
  }

  return (
    <section
      aria-labelledby="notifications-title"
      className="bg-card grid gap-4 rounded-xl border p-4"
    >
      <div>
        <h2 id="notifications-title" className="mb-1 font-semibold">
          {t('notifications.title')}
        </h2>
        <p className="text-muted-foreground text-sm">
          {t('notifications.hint')}
        </p>
      </div>

      <ul className="divide-y">
        {topics.map((setting) => (
          <TopicRow
            key={setting.topic}
            setting={setting}
            pushAvailable={pushAvailable}
            emailAvailable={emailAvailable}
            disabled={update.isPending}
            onChange={change}
          />
        ))}
      </ul>
      {update.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(update.error))}
        </p>
      )}
      {!pushAvailable && (
        <p className="text-muted-foreground text-sm">
          {t('notifications.pushUnavailable')}
        </p>
      )}
      {!emailAvailable && (
        <p className="text-muted-foreground text-sm">
          {t('notifications.emailUnavailable')}
        </p>
      )}

      <ThisDevice publicKey={pushAvailable ? pushPublicKey : null} />

      {turningOff && (
        <Panel
          title={t('notifications.turnOffTitle')}
          onClose={() => setTurningOff(null)}
        >
          <p className="mb-4 text-sm">
            {t('notifications.turnOffHint', {
              topic: t(`notifications.topic.${turningOff.topic}`),
            })}
          </p>
          <div className="grid gap-2">
            <Button
              variant="destructive"
              onClick={() => {
                update.mutate(turningOff)
                setTurningOff(null)
              }}
            >
              {t('notifications.turnOff')}
            </Button>
            <Button
              variant="outline"
              data-autofocus
              onClick={() => setTurningOff(null)}
            >
              {t('notifications.cancel')}
            </Button>
          </div>
        </Panel>
      )}
    </section>
  )
}

interface TopicRowProps {
  setting: TopicSetting
  pushAvailable: boolean
  emailAvailable: boolean
  disabled: boolean
  onChange: (setting: TopicSetting) => void
}

function TopicRow({
  setting,
  pushAvailable,
  emailAvailable,
  disabled,
  onChange,
}: TopicRowProps) {
  const { t } = useTranslation()
  const name = t(`notifications.topic.${setting.topic}`)
  const channels = [
    { key: 'push', available: pushAvailable },
    { key: 'email', available: emailAvailable },
  ] as const
  // The last channel left cannot be unchecked: without channels, the right way is to turn the notice off
  const onlyChannel =
    setting.push && setting.email ? null : setting.push ? 'push' : 'email'

  return (
    <li className="grid gap-2 py-3 first:pt-0 last:pb-0">
      <label className="flex items-center justify-between gap-4 font-medium">
        {name}
        <input
          type="checkbox"
          role="switch"
          className="accent-primary size-5"
          checked={setting.isEnabled}
          disabled={disabled}
          onChange={(event) =>
            onChange({ ...setting, isEnabled: event.currentTarget.checked })
          }
        />
      </label>
      <div
        role="group"
        aria-label={name}
        className="text-muted-foreground flex gap-4 text-sm"
      >
        {channels.map(({ key, available }) => (
          <label key={key} className="flex items-center gap-2">
            <input
              type="checkbox"
              className="accent-primary size-4"
              checked={setting[key]}
              disabled={
                disabled ||
                !setting.isEnabled ||
                !available ||
                onlyChannel === key
              }
              onChange={(event) =>
                onChange({ ...setting, [key]: event.currentTarget.checked })
              }
            />
            {t(`notifications.${key}`)}
          </label>
        ))}
      </div>
    </li>
  )
}

/** The subscription belongs to the browser, so it is turned on in each device apart. */
function ThisDevice({ publicKey }: { publicKey: string | null }) {
  const { t } = useTranslation()
  const pushState = usePushState()
  const toggle = useTogglePush()
  const test = useSendTest()
  const state = pushState.data

  return (
    <div className="grid gap-3 border-t pt-4">
      {publicKey && state === 'unsupported' && (
        <p className="text-muted-foreground text-sm">
          {t('notifications.pushUnsupported')}
        </p>
      )}
      {publicKey && state === 'denied' && (
        <p className="text-muted-foreground text-sm">
          {t('notifications.pushDenied')}
        </p>
      )}
      {publicKey && state === 'on' && (
        <p className="text-sm">{t('notifications.pushOn')}</p>
      )}
      <div className="flex flex-wrap gap-2">
        {publicKey && (state === 'off' || state === 'on') && (
          <Button
            variant="outline"
            disabled={toggle.isPending}
            onClick={() => toggle.mutate(state === 'off' ? publicKey : null)}
          >
            {t(
              state === 'off'
                ? 'notifications.enablePush'
                : 'notifications.disablePush',
            )}
          </Button>
        )}
        <Button
          variant="outline"
          disabled={test.isPending}
          onClick={() => test.mutate()}
        >
          {t('notifications.test')}
        </Button>
      </div>
      {toggle.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(
            toggle.error instanceof DOMException
              ? 'notifications.pushDenied'
              : errorKey(toggle.error),
          )}
        </p>
      )}
      {test.isError && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(test.error))}
        </p>
      )}
      {test.data && (
        <p role="status" className="text-sm">
          {t('notifications.testSent', { count: test.data.devices })}
          {test.data.email && ` ${t('notifications.testSentEmail')}`}
        </p>
      )}
    </div>
  )
}
