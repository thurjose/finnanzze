import { Bell } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { errorKey } from '@/api/client'
import { Panel } from '@/components/Panel'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { noticeText } from './noticeText'
import { useMarkAsRead, useNotices, type Notice } from './queries'

const timeFormat = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
})

/** The bell with the number of unread notices. They always appear here, whatever the settings (D-109). */
export function NoticesButton() {
  const { t } = useTranslation()
  const notices = useNotices()
  const [isOpen, setIsOpen] = useState(false)
  const unread = notices.data?.filter((notice) => !notice.isRead).length ?? 0

  return (
    <>
      <Button
        variant="ghost"
        size="icon"
        className="relative"
        aria-label={t('notices.open', { count: unread })}
        onClick={() => setIsOpen(true)}
      >
        <Bell />
        {unread > 0 && (
          <span
            aria-hidden
            className="bg-primary text-primary-foreground absolute top-0.5 right-0.5 grid h-4 min-w-4 place-items-center rounded-full px-1 text-[0.625rem] font-semibold"
          >
            {unread > 9 ? '9+' : unread}
          </span>
        )}
      </Button>
      {isOpen && (
        <NoticesPanel
          notices={notices}
          unread={unread}
          onClose={() => setIsOpen(false)}
        />
      )}
    </>
  )
}

function NoticesPanel({
  notices,
  unread,
  onClose,
}: {
  notices: ReturnType<typeof useNotices>
  unread: number
  onClose: () => void
}) {
  const { t } = useTranslation()
  const markAsRead = useMarkAsRead()

  return (
    <Panel title={t('notices.title')} onClose={onClose}>
      {notices.isPending && (
        <div
          role="status"
          aria-label={t('common.loading')}
          className="grid gap-2"
        >
          <Skeleton className="h-16" />
          <Skeleton className="h-16" />
        </div>
      )}
      {(notices.isError || markAsRead.isError) && (
        <p role="alert" className="text-destructive text-sm">
          {t(errorKey(notices.error ?? markAsRead.error))}
        </p>
      )}
      {notices.data?.length === 0 && (
        <p className="text-muted-foreground py-6 text-center text-sm">
          {t('notices.empty')}
        </p>
      )}
      {notices.data && notices.data.length > 0 && (
        <>
          <ul className="-mx-2 grid gap-1">
            {notices.data.map((notice) => (
              <NoticeItem
                key={notice.id}
                notice={notice}
                onOpen={() => {
                  if (!notice.isRead) {
                    markAsRead.mutate(notice.id)
                  }
                  onClose()
                }}
              />
            ))}
          </ul>
          {unread > 0 && (
            <Button
              variant="outline"
              className="mt-4 w-full"
              disabled={markAsRead.isPending}
              onClick={() => markAsRead.mutate(undefined)}
            >
              {t('notices.readAll')}
            </Button>
          )}
        </>
      )}
    </Panel>
  )
}

function NoticeItem({
  notice,
  onOpen,
}: {
  notice: Notice
  onOpen: () => void
}) {
  const { t } = useTranslation()
  const { title, body, to } = noticeText(t, notice)
  const content = (
    <>
      <span className="flex items-start gap-2">
        {!notice.isRead && (
          <span
            role="img"
            aria-label={t('notices.unread')}
            className="bg-primary mt-1.5 size-2 shrink-0 rounded-full"
          />
        )}
        <span className="grid gap-0.5">
          <span className="font-medium">{title}</span>
          <span className="text-muted-foreground text-sm">{body}</span>
          <time
            dateTime={notice.createdAt}
            className="text-muted-foreground text-xs"
          >
            {timeFormat.format(new Date(notice.createdAt))}
          </time>
        </span>
      </span>
    </>
  )
  const className = `block rounded-lg p-2 text-left ${notice.isRead ? '' : 'bg-accent/50'}`

  return (
    <li>
      {to ? (
        <Link
          to={to}
          className={`${className} hover:bg-accent`}
          onClick={onOpen}
        >
          {content}
        </Link>
      ) : (
        <div className={className}>{content}</div>
      )}
    </li>
  )
}
