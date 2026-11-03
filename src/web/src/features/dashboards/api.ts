import { queryOptions } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type WorkforceDashboard = components['schemas']['WorkforceDashboard']
export type AccountsDashboard = components['schemas']['AccountsDashboard']
export type FinancialDashboard = components['schemas']['FinancialDashboard']
export type SalesDashboard = components['schemas']['SalesDashboard']
export type HealthColour = components['schemas']['HealthColour']

export const healthTone = { Green: 'ok', Amber: 'warn', Red: 'danger' } as const

export const workforceQuery = queryOptions({
  queryKey: ['dashboards', 'workforce'],
  queryFn: async () => (await api.GET('/api/dashboards/workforce')).data!,
})

export const accountsQuery = queryOptions({
  queryKey: ['dashboards', 'accounts'],
  queryFn: async () => (await api.GET('/api/dashboards/accounts')).data!,
})

export const financialQuery = queryOptions({
  queryKey: ['dashboards', 'financial'],
  queryFn: async () => (await api.GET('/api/dashboards/financial')).data!,
})

export const salesQuery = queryOptions({
  queryKey: ['dashboards', 'sales'],
  queryFn: async () => (await api.GET('/api/dashboards/sales')).data!,
})

/** "2026-10" as "Oct 2026". */
export const shortMonth = (month: string) =>
  new Intl.DateTimeFormat('en-GB', { month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${month}-01T00:00:00Z`))
