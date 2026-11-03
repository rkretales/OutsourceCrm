import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type PortalUser = components['schemas']['PortalUser']

export const portalUsersQuery = queryOptions({
  queryKey: ['portal', 'users'],
  queryFn: async () => (await api.GET('/api/portal/users')).data ?? [],
})

export const portalRolesQuery = queryOptions({
  queryKey: ['portal', 'roles'],
  queryFn: async () => (await api.GET('/api/portal/roles')).data ?? [],
})

export function useInvitePortalColleague() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['InvitePersonRequest']) => (await api.POST('/api/portal/users', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: portalUsersQuery.queryKey }),
  })
}
