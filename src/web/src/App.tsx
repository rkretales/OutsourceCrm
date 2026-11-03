import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider, createMemoryHistory, createRouter } from '@tanstack/react-router'
import { useState } from 'react'
import { RouteError } from './components/ui/RouteError'
import { routeTree } from './routeTree.gen'

export function createAppRouter(queryClient: QueryClient, initialPath?: string) {
  return createRouter({
    routeTree,
    context: { queryClient },
    defaultPreload: 'intent',
    // A failed page load shows inside the layout, so navigation stays usable.
    defaultErrorComponent: RouteError,
    history: initialPath ? createMemoryHistory({ initialEntries: [initialPath] }) : undefined,
  })
}

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>
  }
}

/** The whole app. Tests pass `initialPath` to start on a given route without a browser URL. */
export function App({ initialPath }: { initialPath?: string }) {
  const [queryClient] = useState(
    () => new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: 30_000 } } }),
  )
  const [router] = useState(() => createAppRouter(queryClient, initialPath))

  return (
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  )
}
