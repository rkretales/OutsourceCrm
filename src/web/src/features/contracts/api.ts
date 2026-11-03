import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type ContractListItem = components['schemas']['ContractListItem']
export type ContractDetail = components['schemas']['ContractDetail']
export type ContractStatus = components['schemas']['ContractStatus']
export type BillingModel = components['schemas']['BillingModel']
export type RateLine = components['schemas']['RateLineResponse']
export type ContractTerms = components['schemas']['ChangeContractRequest']

export const contractsQuery = ({ page, clientId }: { page: number; clientId?: string }) =>
  queryOptions({
    queryKey: ['contracts', { page, clientId }],
    queryFn: async () =>
      (
        await api.GET('/api/contracts', {
          params: { query: { page, clientId } },
        })
      ).data!,
    placeholderData: keepPreviousData,
  })

export type RenewalWindow = 30 | 60 | 90

export const renewalsDueQuery = (window: RenewalWindow) =>
  queryOptions({
    queryKey: ['contracts', 'renewals-due', window],
    queryFn: async () => (await api.GET('/api/contracts/renewals-due', { params: { query: { window } } })).data ?? [],
  })

export const contractQuery = (id: string) =>
  queryOptions({
    queryKey: ['contracts', id],
    queryFn: async () => (await api.GET('/api/contracts/{id}', { params: { path: { id } } })).data!,
  })

export function useCreateContract() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['CreateContractRequest']) => (await api.POST('/api/contracts', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['contracts'] }),
  })
}

export function useChangeContract(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: ContractTerms) => {
      await api.PATCH('/api/contracts/{id}', {
        params: { path: { id } },
        body,
      })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['contracts'] }),
  })
}

export function useAddRateLine(contractId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['AddRateLineRequest']) =>
      (
        await api.POST('/api/contracts/{id}/rate-lines', {
          params: { path: { id: contractId } },
          body,
        })
      ).data!,
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: contractQuery(contractId).queryKey,
      }),
  })
}

export function useEndRateLine(contractId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, effectiveTo }: { id: string; effectiveTo: string }) => {
      await api.PATCH('/api/rate-lines/{id}', {
        params: { path: { id } },
        body: { effectiveTo },
      })
    },
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: contractQuery(contractId).queryKey,
      }),
  })
}

export const contractStatusTone = {
  Upcoming: 'accent',
  Active: 'ok',
  Ended: 'neutral',
} as const

export const billingModelLabel: Record<BillingModel, string> = {
  PerSeatMonthly: 'Per seat, monthly',
  Hourly: 'Hourly',
}

export const contractTitle = (c: { reference?: string | null }) => c.reference ?? 'Contract without reference'
