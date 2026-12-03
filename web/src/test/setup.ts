import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

// Remove the rendered components so one test never sees the page of another
afterEach(() => {
  cleanup()
})

// jsdom does not open dialogs yet, and browsers do
HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
  this.open = true
}
HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
  this.open = false
}

// jsdom has no screen, so no media query ever matches
window.matchMedia = ((query: string) => ({
  matches: false,
  media: query,
  addEventListener: () => undefined,
  removeEventListener: () => undefined,
})) as unknown as typeof window.matchMedia

// jsdom does not measure elements, so charts that follow their size get a fixed one
globalThis.ResizeObserver = class {
  observe() {}
  unobserve() {}
  disconnect() {}
}
