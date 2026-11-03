import type { QueryClient } from '@tanstack/react-query'
import { redirect } from '@tanstack/react-router'
import { meQuery, useMe } from './session'

/**
 * For a route's `beforeLoad`: sends the user home when they lack the permission, rather than
 * rendering a page whose every request the API would refuse.
 */
export async function requirePermission(queryClient: QueryClient, permission: string, home: '/' | '/portal' = '/') {
  const me = await queryClient.ensureQueryData(meQuery)
  if (!me?.permissions.includes(permission)) throw redirect({ to: home })
}

/** Whether the signed-in user holds a permission. The API enforces the same check; this only hides what would be refused. */
export function useCan(permission: string): boolean {
  return useMe().permissions.includes(permission)
}
