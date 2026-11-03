import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type Deal = components['schemas']['DealResponse']
export type DealStage = components['schemas']['DealStage']
export type DealKind = components['schemas']['DealKind']

export const openStages = ['Lead', 'Qualified', 'Proposal', 'Negotiation'] as const satisfies DealStage[]

export const stageProbability: Record<(typeof openStages)[number], number> = { Lead: 10, Qualified: 25, Proposal: 50, Negotiation: 75 }

export const kindLabel: Record<DealKind, string> = { NewClient: 'New client', Expansion: 'Expansion', Renewal: 'Renewal' }

export const stageTone = {
  Lead: 'neutral',
  Qualified: 'neutral',
  Proposal: 'accent',
  Negotiation: 'accent',
  Won: 'ok',
  Lost: 'danger',
} as const

/** The board needs every open deal at once; a hundred is the API's largest page. */
export const boardDealsQuery = queryOptions({
  queryKey: ['deals', 'board'],
  queryFn: async () => (await api.GET('/api/deals', { params: { query: { open: true, pageSize: 100 } } })).data!,
})

export const dealsQuery = (page: number) =>
  queryOptions({
    queryKey: ['deals', 'list', { page }],
    queryFn: async () => (await api.GET('/api/deals', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const forecastQuery = queryOptions({
  queryKey: ['deals', 'forecast'],
  queryFn: async () => (await api.GET('/api/deals/forecast')).data!,
})

export const dealQuery = (id: string) =>
  queryOptions({
    queryKey: ['deals', id],
    queryFn: async () => (await api.GET('/api/deals/{id}', { params: { path: { id } } })).data!,
  })

/** Clients a deal can be for. A company's clients and prospects fit in one page of the API's largest size. */
export const dealClientsQuery = queryOptions({
  queryKey: ['clients', 'deal-options'],
  queryFn: async () => (await api.GET('/api/clients', { params: { query: { pageSize: 100 } } })).data!.items,
})

export function useOpenDeal() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['OpenDealRequest']) => (await api.POST('/api/deals', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['deals'] }),
  })
}

export type WinOutcome = components['schemas']['WinDealResponse']

export function useWinDeal(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () => (await api.POST('/api/deals/{id}/win', { params: { path: { id } } })).data!,
    // A won new-client deal also changes the client's status.
    onSuccess: () =>
      Promise.all([queryClient.invalidateQueries({ queryKey: ['deals'] }), queryClient.invalidateQueries({ queryKey: ['clients'] })]),
  })
}

export function useLoseDeal(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (reason: string) => {
      await api.POST('/api/deals/{id}/lose', { params: { path: { id } }, body: { reason } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['deals'] }),
  })
}

export function useMoveDealStage(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (stage: DealStage) => {
      await api.POST('/api/deals/{id}/stage', { params: { path: { id } }, body: { stage } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['deals'] }),
  })
}
