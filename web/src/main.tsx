import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { ApiError } from './api/client'
import { App } from './App'
import { startAppearance } from './features/settings/appearance'
import './i18n'
import './index.css'

const root = document.getElementById('root')

if (!root) {
  throw new Error('Element #root not found in index.html')
}

startAppearance()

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
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
)
