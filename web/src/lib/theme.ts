const darkQuery = window.matchMedia('(prefers-color-scheme: dark)')

function apply() {
  document.documentElement.dataset.mode = darkQuery.matches ? 'dark' : 'light'
}

/** Follows the system theme. The manual choice comes with the appearance settings. */
export function startTheme() {
  apply()
  darkQuery.addEventListener('change', apply)
}
