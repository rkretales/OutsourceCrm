import { queryOptions, useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { ApiError, api, resetAntiforgeryToken } from '@/api/client'
import type { components } from '@/api/schema'

export type Me = components['schemas']['Me']

/** The signed-in user, or null when there is no session. */
export const meQuery = queryOptions({
  queryKey: ['me'],
  queryFn: async (): Promise<Me | null> => {
    try {
      const { data } = await api.GET('/api/me')
      return data ?? null
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) return null
      throw error
    }
  },
})

/** For components under the signed-in layout, where the session is already known to exist. */
export function useMe(): Me {
  const { data } = useSuspenseQuery(meQuery)
  if (!data) throw new Error('useMe is only valid inside the signed-in layout.')
  return data
}

export function useSignIn() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (credentials: { email: string; password: string }) => {
      await api.POST('/api/auth/sign-in', { body: credentials })
    },
    onSuccess: async () => {
      resetAntiforgeryToken()
      // Fetch the new session now: route guards read the cache, and a stale "signed out" entry would bounce the user back.
      await queryClient.fetchQuery({ ...meQuery, staleTime: 0 })
    },
  })
}

export function useSignOut() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () => {
      await api.POST('/api/auth/sign-out')
    },
    onSuccess: () => {
      resetAntiforgeryToken()
      queryClient.clear()
    },
  })
}
