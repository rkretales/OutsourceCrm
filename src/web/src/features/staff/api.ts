import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type StaffMember = components['schemas']['StaffMemberResponse']
export type Deployment = components['schemas']['DeploymentResponse']
export type DeploymentStatus = components['schemas']['DeploymentStatus']
export type EndReason = NonNullable<components['schemas']['EndReason']>
export type BenchEntry = components['schemas']['BenchEntry']

export const deploymentStatusTone = { Pending: 'accent', Active: 'ok', Ended: 'neutral', Cancelled: 'neutral' } as const

export const endReasonLabel: Record<EndReason, string> = {
  Resigned: 'Resigned',
  Terminated: 'Terminated',
  ClientEnded: 'Ended by the client',
  ContractEnded: 'Contract ended',
  Redeployed: 'Redeployed',
}

export const staffQuery = (page: number, search: string) =>
  queryOptions({
    queryKey: ['staff', { page, search }],
    queryFn: async () => (await api.GET('/api/staff', { params: { query: { page, search: search || undefined } } })).data!,
    placeholderData: keepPreviousData,
  })

export const staffMemberQuery = (id: string) =>
  queryOptions({
    queryKey: ['staff', id],
    queryFn: async () => (await api.GET('/api/staff/{id}', { params: { path: { id } } })).data!,
  })

export const benchQuery = (page: number) =>
  queryOptions({
    queryKey: ['staff', 'bench', { page }],
    queryFn: async () => (await api.GET('/api/staff/bench', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const deploymentsQuery = (filter: { staffMemberId?: string; clientId?: string; current?: boolean; page?: number }) =>
  queryOptions({
    queryKey: ['deployments', filter],
    queryFn: async () => (await api.GET('/api/deployments', { params: { query: filter } })).data!,
  })

function useInvalidateStaff() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: ['staff'] }),
      queryClient.invalidateQueries({ queryKey: ['deployments'] }),
      // Ending with a replacement, or a no-show, changes recruitment too.
      queryClient.invalidateQueries({ queryKey: ['headcount-requests'] }),
    ])
}

export function useAddStaffMember() {
  const invalidate = useInvalidateStaff()
  return useMutation({
    mutationFn: async (body: components['schemas']['AddStaffMemberRequest']) => (await api.POST('/api/staff', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useChangeStaffMember(id: string) {
  const invalidate = useInvalidateStaff()
  return useMutation({
    mutationFn: async (body: components['schemas']['ChangeStaffMemberRequest']) => {
      await api.PATCH('/api/staff/{id}', { params: { path: { id } }, body })
    },
    onSuccess: invalidate,
  })
}

export function useEndDeployment() {
  const invalidate = useInvalidateStaff()
  return useMutation({
    mutationFn: async ({ id, ...body }: components['schemas']['EndDeploymentRequest'] & { id: string }) =>
      (await api.POST('/api/deployments/{id}/end', { params: { path: { id } }, body })).data,
    onSuccess: invalidate,
  })
}

/** The roles a client can be staffed in today, for placing someone from the bench. */
export const currentRatesQuery = (clientId: string) =>
  queryOptions({
    queryKey: ['contracts', 'current-rates', clientId],
    queryFn: async () => (await api.GET('/api/contracts/current-rates', { params: { query: { clientId } } })).data ?? [],
    enabled: clientId !== '',
  })

export function useDeployFromBench() {
  const invalidate = useInvalidateStaff()
  return useMutation({
    mutationFn: async (body: components['schemas']['DeployFromBenchRequest']) => (await api.POST('/api/deployments', { body })).data!,
    onSuccess: invalidate,
  })
}

/** A monthly cost as typed in a form: empty, or an amount with up to two decimals. */
export const costPattern = /^\d+(\.\d{1,2})?$/

export function useCancelDeployment() {
  const invalidate = useInvalidateStaff()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.POST('/api/deployments/{id}/cancel', { params: { path: { id } } })
    },
    onSuccess: invalidate,
  })
}
