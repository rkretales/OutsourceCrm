import { queryOptions } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type TeamMember = components['schemas']['TeamMember']

export const portalTeamQuery = queryOptions({
  queryKey: ['portal', 'team'],
  queryFn: async () => (await api.GET('/api/portal/team')).data ?? [],
})
