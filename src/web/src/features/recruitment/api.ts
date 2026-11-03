import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type HeadcountRequest = components['schemas']['HeadcountRequestResponse']
export type HeadcountRequestStatus = components['schemas']['HeadcountRequestStatus']
export type Application = components['schemas']['ApplicationResponse']
export type ApplicationStage = components['schemas']['ApplicationStage']
export type Candidate = components['schemas']['CandidateResponse']

export const requestStatusLabel: Record<HeadcountRequestStatus, string> = {
  AwaitingContract: 'Awaiting contract',
  Open: 'Open',
  Filled: 'Filled',
  Cancelled: 'Cancelled',
}

export const requestStatusTone = { AwaitingContract: 'warn', Open: 'accent', Filled: 'ok', Cancelled: 'neutral' } as const

/** The stages an application moves through, in order. Hired, Rejected and Withdrawn have their own actions. */
export const forwardStages = ['Sourced', 'Screening', 'InternalInterview', 'SubmittedToClient', 'ClientInterview', 'Offer'] as const

export const stageLabel: Record<ApplicationStage, string> = {
  Sourced: 'Sourced',
  Screening: 'Screening',
  InternalInterview: 'Internal interview',
  SubmittedToClient: 'Submitted to client',
  ClientInterview: 'Client interview',
  Offer: 'Offer',
  Hired: 'Hired',
  Rejected: 'Rejected',
  Withdrawn: 'Withdrawn',
}

export const stageTone = {
  Sourced: 'neutral',
  Screening: 'neutral',
  InternalInterview: 'neutral',
  SubmittedToClient: 'accent',
  ClientInterview: 'accent',
  Offer: 'warn',
  Hired: 'ok',
  Rejected: 'danger',
  Withdrawn: 'neutral',
} as const

export const requestsQuery = (page: number) =>
  queryOptions({
    queryKey: ['headcount-requests', { page }],
    queryFn: async () => (await api.GET('/api/headcount-requests', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const requestQuery = (id: string) =>
  queryOptions({
    queryKey: ['headcount-requests', id],
    queryFn: async () => (await api.GET('/api/headcount-requests/{id}', { params: { path: { id } } })).data!,
  })

export const applicationsQuery = (requestId: string) =>
  queryOptions({
    queryKey: ['headcount-requests', requestId, 'applications'],
    queryFn: async () => (await api.GET('/api/headcount-requests/{id}/applications', { params: { path: { id: requestId } } })).data ?? [],
  })

export const candidatesQuery = (page: number, search: string) =>
  queryOptions({
    queryKey: ['candidates', { page, search }],
    queryFn: async () => (await api.GET('/api/candidates', { params: { query: { page, search: search || undefined } } })).data!,
    placeholderData: keepPreviousData,
  })

/** Candidates to pick from when putting one forward; the largest page the API serves. */
export const candidateOptionsQuery = queryOptions({
  queryKey: ['candidates', 'options'],
  queryFn: async () => (await api.GET('/api/candidates', { params: { query: { pageSize: 100 } } })).data!.items,
})

function useInvalidateRecruitment() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: ['headcount-requests'] }),
      queryClient.invalidateQueries({ queryKey: ['candidates'] }),
    ])
}

export function useRaiseRequest() {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async (body: components['schemas']['RaiseHeadcountRequestRequest']) =>
      (await api.POST('/api/headcount-requests', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useCancelRequest(id: string) {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async () => {
      await api.POST('/api/headcount-requests/{id}/cancel', { params: { path: { id } } })
    },
    onSuccess: invalidate,
  })
}

export function useAddCandidate() {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async (body: components['schemas']['AddCandidateRequest']) => (await api.POST('/api/candidates', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useApply(requestId: string) {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async (candidateId: string) =>
      (await api.POST('/api/headcount-requests/{id}/applications', { params: { path: { id: requestId } }, body: { candidateId } })).data!,
    onSuccess: invalidate,
  })
}

export function useMoveApplication() {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async ({ id, stage }: { id: string; stage: ApplicationStage }) => {
      await api.POST('/api/applications/{id}/stage', { params: { path: { id } }, body: { stage } })
    },
    onSuccess: invalidate,
  })
}

export function useCloseApplication() {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async ({ id, action, reason }: { id: string; action: 'reject' | 'withdraw'; reason: string }) => {
      const path = action === 'reject' ? '/api/applications/{id}/reject' : '/api/applications/{id}/withdraw'
      await api.POST(path, { params: { path: { id } }, body: { reason } })
    },
    onSuccess: invalidate,
  })
}

export function useHire() {
  const invalidate = useInvalidateRecruitment()
  return useMutation({
    mutationFn: async ({ id, startDate }: { id: string; startDate: string }) =>
      (await api.POST('/api/applications/{id}/hire', { params: { path: { id } }, body: { startDate } })).data!,
    onSuccess: invalidate,
  })
}
