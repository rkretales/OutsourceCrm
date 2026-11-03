import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type RequestListItem = components['schemas']['RequestListItem']
export type RequestDetail = components['schemas']['RequestDetail']
export type RequestStatus = components['schemas']['RequestStatus']
export type RequestPriority = components['schemas']['RequestPriority']
export type RequestCategory = components['schemas']['RequestCategory']
export type SlaView = components['schemas']['SlaView']

export const statusLabel: Record<RequestStatus, string> = {
  Open: 'Open',
  InProgress: 'In progress',
  WaitingOnClient: 'Waiting on client',
  Resolved: 'Resolved',
  Closed: 'Closed',
}

export const statusTone = { Open: 'accent', InProgress: 'accent', WaitingOnClient: 'warn', Resolved: 'ok', Closed: 'neutral' } as const

export const priorityTone = { P1: 'danger', P2: 'warn', P3: 'neutral', P4: 'neutral' } as const

export const categoryLabel: Record<RequestCategory, string> = {
  General: 'General',
  StaffIssue: 'Staff issue',
  Replacement: 'Replacement',
  BillingQuery: 'Billing query',
  Offboarding: 'Offboarding',
}

/** Where a request can go from each status, as the API allows (a reopen only within seven days, checked by the API). */
export const nextStatuses: Record<RequestStatus, RequestStatus[]> = {
  Open: ['InProgress', 'WaitingOnClient', 'Resolved'],
  InProgress: ['Open', 'WaitingOnClient', 'Resolved'],
  WaitingOnClient: ['Open', 'InProgress', 'Resolved'],
  Resolved: ['Open', 'Closed'],
  Closed: [],
}

export const requestsQuery = (page: number, open: boolean) =>
  queryOptions({
    queryKey: ['requests', { page, open }],
    queryFn: async () => (await api.GET('/api/requests', { params: { query: { page, open: open || undefined } } })).data!,
    placeholderData: keepPreviousData,
  })

export const requestQuery = (id: string) =>
  queryOptions({
    queryKey: ['requests', id],
    queryFn: async () => (await api.GET('/api/requests/{id}', { params: { path: { id } } })).data!,
  })

export const portalRequestsQuery = (page: number) =>
  queryOptions({
    queryKey: ['portal', 'requests', { page }],
    queryFn: async () => (await api.GET('/api/portal/requests', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const portalRequestQuery = (id: string) =>
  queryOptions({
    queryKey: ['portal', 'requests', id],
    queryFn: async () => (await api.GET('/api/portal/requests/{id}', { params: { path: { id } } })).data!,
  })

function useInvalidate(key: string[]) {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: key })
}

export function useRaiseRequest() {
  const invalidate = useInvalidate(['requests'])
  return useMutation({
    mutationFn: async (body: components['schemas']['RaiseRequestRequest']) => (await api.POST('/api/requests', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useReply(id: string) {
  const invalidate = useInvalidate(['requests'])
  return useMutation({
    mutationFn: async (body: { body: string; internalNote: boolean }) => {
      await api.POST('/api/requests/{id}/messages', { params: { path: { id } }, body })
    },
    onSuccess: invalidate,
  })
}

export function useMoveRequest(id: string) {
  const invalidate = useInvalidate(['requests'])
  return useMutation({
    mutationFn: async (status: RequestStatus) => {
      await api.POST('/api/requests/{id}/status', { params: { path: { id } }, body: { status } })
    },
    onSuccess: invalidate,
  })
}

export function useChangeRequest(id: string) {
  const invalidate = useInvalidate(['requests'])
  return useMutation({
    mutationFn: async (body: components['schemas']['ChangeRequestRequest']) => {
      await api.PATCH('/api/requests/{id}', { params: { path: { id } }, body })
    },
    onSuccess: invalidate,
  })
}

export function useRaisePortalRequest() {
  const invalidate = useInvalidate(['portal', 'requests'])
  return useMutation({
    mutationFn: async (body: components['schemas']['RaiseRequestPortalRequest']) =>
      (await api.POST('/api/portal/requests', { body })).data!,
    onSuccess: invalidate,
  })
}

export function usePortalReply(id: string) {
  const invalidate = useInvalidate(['portal', 'requests'])
  return useMutation({
    mutationFn: async (body: string) => {
      await api.POST('/api/portal/requests/{id}/messages', { params: { path: { id } }, body: { body } })
    },
    onSuccess: invalidate,
  })
}
