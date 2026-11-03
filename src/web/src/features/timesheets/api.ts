import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type Timesheet = components['schemas']['TimesheetResponse']
export type TimesheetStatus = components['schemas']['TimesheetStatus']

export const timesheetStatusTone = { Draft: 'neutral', Submitted: 'accent', Approved: 'ok', Rejected: 'danger' } as const

export const dayNames = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'] as const

export const timesheetsQuery = (page: number) =>
  queryOptions({
    queryKey: ['timesheets', { page }],
    queryFn: async () => (await api.GET('/api/timesheets', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

/** Deployments billed by the hour that may still have hours to log: current ones, and any that ended in the last month. */
export const hourlyDeploymentsQuery = (since: string) =>
  queryOptions({
    queryKey: ['deployments', 'hourly', since],
    queryFn: async () =>
      (await api.GET('/api/deployments', { params: { query: { billingModel: 'Hourly', workingSince: since, pageSize: 100 } } })).data
        ?.items ?? [],
  })

/** The day a month ago, as yyyy-mm-dd: how far back the timesheet picker looks for ended deployments. */
export const aMonthAgo = () => new Date(Date.now() - 31 * 86_400_000).toISOString().slice(0, 10)

/** Hours as typed: "7.5", ".5", "7." and "7,5" all mean what they look like. */
export const parseHours = (value: string) => Number(value.trim().replace(',', '.') || '0')

export const portalTimesheetsQuery = (page: number) =>
  queryOptions({
    queryKey: ['portal', 'timesheets', { page }],
    queryFn: async () => (await api.GET('/api/portal/timesheets', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

function useInvalidate(key: string[]) {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: key })
}

export function useCreateTimesheet() {
  const invalidate = useInvalidate(['timesheets'])
  return useMutation({
    mutationFn: async (body: components['schemas']['CreateTimesheetRequest']) => (await api.POST('/api/timesheets', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useChangeTimesheet() {
  const invalidate = useInvalidate(['timesheets'])
  return useMutation({
    mutationFn: async ({ id, hours }: { id: string; hours: number[] }) => {
      await api.PUT('/api/timesheets/{id}', { params: { path: { id } }, body: { hours } })
    },
    onSuccess: invalidate,
  })
}

export function useSubmitTimesheet() {
  const invalidate = useInvalidate(['timesheets'])
  return useMutation({
    mutationFn: async (id: string) => {
      await api.POST('/api/timesheets/{id}/submit', { params: { path: { id } } })
    },
    onSuccess: invalidate,
  })
}

export function useDecideTimesheet() {
  const invalidate = useInvalidate(['portal', 'timesheets'])
  return useMutation({
    mutationFn: async ({ id, decision, comment }: { id: string; decision: 'approve' | 'reject'; comment?: string }) => {
      if (decision === 'approve') await api.POST('/api/portal/timesheets/{id}/approve', { params: { path: { id } } })
      else await api.POST('/api/portal/timesheets/{id}/reject', { params: { path: { id } }, body: { comment: comment ?? '' } })
    },
    onSuccess: invalidate,
  })
}
