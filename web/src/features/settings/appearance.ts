import type { Schemas } from '@/api/client'
import { i18n } from '@/i18n'

export type Preferences = Schemas['PreferencesDto']

const cacheKey = 'finnanzze.preferences'
const defaults: Preferences = {
  theme: 'auto',
  color: 'indigo',
  language: 'auto',
}
const darkQuery = window.matchMedia('(prefers-color-scheme: dark)')

let current = defaults

function readCache(): Preferences {
  try {
    const saved = JSON.parse(
      localStorage.getItem(cacheKey) ?? '{}',
    ) as Partial<Preferences>
    return { ...defaults, ...saved }
  } catch {
    return defaults
  }
}

/** Changes the page and remembers the choice on this device, so the next visit already opens with it. */
export function applyAppearance(preferences: Preferences) {
  current = preferences
  localStorage.setItem(cacheKey, JSON.stringify(preferences))

  const { theme, color, language } = preferences
  const isDark = theme === 'dark' || (theme === 'auto' && darkQuery.matches)
  document.documentElement.dataset.mode = isDark ? 'dark' : 'light'
  document.documentElement.dataset.brand = color

  const languageTag = {
    auto: navigator.language,
    portuguese: 'pt',
    english: 'en',
  }[language]
  if (i18n.language !== languageTag) {
    void i18n.changeLanguage(languageTag)
  }
}

/** Runs before the first render, so the page never flashes in another color. */
export function startAppearance() {
  applyAppearance(readCache())
  darkQuery.addEventListener('change', () => applyAppearance(current))
}
