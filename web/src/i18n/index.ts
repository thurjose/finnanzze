import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'
import { en } from './en'
import { pt } from './pt'

declare module 'i18next' {
  interface CustomTypeOptions {
    resources: { translation: typeof pt }
    keySeparator: false
    nsSeparator: false
  }
}

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: { pt: { translation: pt }, en: { translation: en } },
    fallbackLng: 'en',
    supportedLngs: ['pt', 'en'],
    nonExplicitSupportedLngs: true,
    keySeparator: false,
    nsSeparator: false,
    interpolation: { escapeValue: false }, // React already escapes
    detection: { order: ['navigator'], caches: [] },
  })

i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language.startsWith('pt') ? 'pt-BR' : 'en'
})

export { i18n }
