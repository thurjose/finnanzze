import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

// Remove the rendered components so one test never sees the page of another
afterEach(() => {
  cleanup()
})
