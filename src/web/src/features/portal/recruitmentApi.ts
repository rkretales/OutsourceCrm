import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type PortalCandidate = components['schemas']['PortalCandidate']

export const portalRequestsQuery = (page: number) =>
  queryOptions({
    queryKey: ['portal', 'headcount-requests', { page }],
    queryFn: async () => (await api.GET('/api/portal/headcount-requests', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const portalCandidatesQuery = (page: number) =>
  queryOptions({
    queryKey: ['portal', 'candidates', { page }],
    queryFn: async () => (await api.GET('/api/portal/candidates', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export function useAskForStaff() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['RaiseHeadcountRequestPortalRequest']) =>
      (await api.POST('/api/portal/headcount-requests', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['portal', 'headcount-requests'] }),
  })
}

export function useDecideCandidate() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, decision }: { id: string; decision: 'approve' | 'decline' }) => {
      const path = decision === 'approve' ? '/api/portal/applications/{id}/approve' : '/api/portal/applications/{id}/decline'
      await api.POST(path, { params: { path: { id } } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['portal', 'candidates'] }),
  })
}
