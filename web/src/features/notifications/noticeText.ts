import type { TFunction } from 'i18next'
import { formatMoney } from '@/lib/format'
import type { Notice } from './queries'

/** The title, the text and the page of a notice, in the language of the screen. */
export function noticeText(t: TFunction, notice: Notice) {
  // "2026-12-15" becomes "15/12", the same as in the email
  const date = notice.date
    ? `${notice.date.slice(8)}/${notice.date.slice(5, 7)}`
    : ''
  const values = {
    subject: notice.subject,
    date,
    amount: formatMoney(notice.amount ?? 0),
    device: notice.subject || t('notices.unknownDevice'),
  }
  const to = {
    billClosing: '/cards',
    billDue: '/cards',
    newDevice: '/settings',
    syncFailed: '/settings',
    syncStale: '/settings',
    authorizationExpiring: '/settings',
    authorizationExpired: '/settings',
    clientSecretExpiring: '/settings',
  }[notice.type]

  return {
    title: t(`notices.${notice.type}`, values),
    body: t(`notices.${notice.type}Body`, values),
    to,
  }
}
