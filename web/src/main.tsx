import {
  QueryCache,
  QueryClient,
  QueryClientProvider,
} from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { ApiError } from './api/client'
import { App } from './App'
import { sessionKey } from './features/auth/session'
import { startAppearance } from './features/settings/appearance'
import './i18n'
import './index.css'

const root = document.getElementById('root')

if (!root) {
  throw new Error('Element #root not found in index.html')
}

startAppearance()

const queryClient = new QueryClient({
  queryCache: new QueryCache({
    // The session ended, here or on another device: asking for it again shows the sign-in page
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401) {
        void queryClient.invalidateQueries({ queryKey: sessionKey })
      }
    },
  }),
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      // Trying again only helps when the server did not answer
      retry: (count, error) => !(error instanceof ApiError) && count < 2,
    },
  },
})

createRoot(root).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
)

// Only in the built app: in development it would serve old files
if (import.meta.env.PROD && 'serviceWorker' in navigator) {
  void navigator.serviceWorker.register('/sw.js')
}
