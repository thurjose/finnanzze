import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { ApiError } from './api/client'
import { App } from './App'
import './i18n'
import './index.css'
import { startTheme } from './lib/theme'

const root = document.getElementById('root')

if (!root) {
  throw new Error('Element #root not found in index.html')
}

startTheme()

const queryClient = new QueryClient({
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
      <App />
    </QueryClientProvider>
  </StrictMode>,
)
