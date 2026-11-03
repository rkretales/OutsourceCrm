import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type InvoiceListItem = components['schemas']['InvoiceListItem']
export type InvoiceDetail = components['schemas']['InvoiceDetail']
export type InvoiceLine = components['schemas']['InvoiceLineResponse']
export type InvoiceStatus = components['schemas']['InvoiceStatus']

export const invoiceStatusTone = { Draft: 'neutral', Issued: 'accent', Paid: 'ok', Void: 'neutral' } as const

/** "2026-10" as "October 2026". */
export const monthLabel = (month: string) =>
  new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${month}-01T00:00:00Z`))

export const invoicesQuery = (page: number) =>
  queryOptions({
    queryKey: ['invoices', { page }],
    queryFn: async () => (await api.GET('/api/invoices', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const invoiceQuery = (id: string) =>
  queryOptions({
    queryKey: ['invoices', id],
    queryFn: async () => (await api.GET('/api/invoices/{id}', { params: { path: { id } } })).data!,
  })

export const portalInvoicesQuery = (page: number) =>
  queryOptions({
    queryKey: ['portal', 'invoices', { page }],
    queryFn: async () => (await api.GET('/api/portal/invoices', { params: { query: { page } } })).data!,
    placeholderData: keepPreviousData,
  })

export const portalInvoiceQuery = (id: string) =>
  queryOptions({
    queryKey: ['portal', 'invoices', id],
    queryFn: async () => (await api.GET('/api/portal/invoices/{id}', { params: { path: { id } } })).data!,
  })

function useInvalidateInvoices() {
  const queryClient = useQueryClient()
  // Runs and voids change which hours are billed, which the timesheet pages show.
  return () =>
    Promise.all([queryClient.invalidateQueries({ queryKey: ['invoices'] }), queryClient.invalidateQueries({ queryKey: ['timesheets'] })])
}

export function useRunInvoices() {
  const invalidate = useInvalidateInvoices()
  return useMutation({
    mutationFn: async (month: string) => (await api.POST('/api/invoice-runs', { body: { month } })).data!,
    onSuccess: invalidate,
  })
}

export function useAddLine(id: string) {
  const invalidate = useInvalidateInvoices()
  return useMutation({
    mutationFn: async (body: components['schemas']['ManualLinesRequest']) =>
      (await api.POST('/api/invoices/{id}/lines', { params: { path: { id } }, body })).data!,
    onSuccess: invalidate,
  })
}

export function useRemoveLine(id: string) {
  const invalidate = useInvalidateInvoices()
  return useMutation({
    mutationFn: async (lineId: string) => {
      await api.DELETE('/api/invoices/{id}/lines/{lineId}', { params: { path: { id, lineId } } })
    },
    onSuccess: invalidate,
  })
}

export function useInvoiceAction(id: string) {
  const invalidate = useInvalidateInvoices()
  return useMutation({
    mutationFn: async (action: { kind: 'issue' } | { kind: 'void' } | { kind: 'payment'; paidOn: string }) => {
      if (action.kind === 'issue') await api.POST('/api/invoices/{id}/issue', { params: { path: { id } } })
      else if (action.kind === 'void') await api.POST('/api/invoices/{id}/void', { params: { path: { id } } })
      else await api.POST('/api/invoices/{id}/payment', { params: { path: { id } }, body: { paidOn: action.paidOn } })
    },
    onSuccess: invalidate,
  })
}
