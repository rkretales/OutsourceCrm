import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type ClientListItem = components['schemas']['ClientListItem']
export type ClientDetail = components['schemas']['ClientDetail']
export type ClientStatus = components['schemas']['ClientStatus']
export type Person = components['schemas']['PersonSummary']

export interface ClientFilters {
  page: number
  search: string
}

export const clientsQuery = ({ page, search }: ClientFilters) =>
  queryOptions({
    queryKey: ['clients', { page, search }],
    queryFn: async () => (await api.GET('/api/clients', { params: { query: { page, search: search || undefined } } })).data!,
    // Keep the current page on screen while the next one loads, instead of flashing an empty table.
    placeholderData: keepPreviousData,
  })

export const clientQuery = (id: string) =>
  queryOptions({
    queryKey: ['clients', id],
    queryFn: async () => (await api.GET('/api/clients/{id}', { params: { path: { id } } })).data!,
  })

/** Clients to pick from in a form (a deal, a headcount request): the API's largest page, which covers a company's client list. */
export const clientOptionsQuery = queryOptions({
  queryKey: ['clients', 'options'],
  queryFn: async () => (await api.GET('/api/clients', { params: { query: { pageSize: 100 } } })).data!.items,
})

export const teamOptionsQuery = queryOptions({
  queryKey: ['clients', 'team-options'],
  queryFn: async () => (await api.GET('/api/clients/team-options')).data ?? [],
})

export function useCreateClient() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['CreateClientRequest']) => (await api.POST('/api/clients', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['clients'] }),
  })
}

export function useChangeClient(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['ChangeClientRequest']) => {
      await api.PATCH('/api/clients/{id}', { params: { path: { id: clientId } }, body })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['clients'] }),
  })
}

export function useReplaceAccountTeam(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (userIds: string[]) => {
      await api.PUT('/api/clients/{id}/account-team', { params: { path: { id: clientId } }, body: { userIds } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['clients', clientId] }),
  })
}

export type Contact = components['schemas']['ContactResponse']

export const contactsQuery = (clientId: string) =>
  queryOptions({
    queryKey: ['clients', clientId, 'contacts'],
    queryFn: async () => (await api.GET('/api/clients/{clientId}/contacts', { params: { path: { clientId } } })).data ?? [],
  })

export function useAddContact(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['AddContactRequest']) =>
      (await api.POST('/api/clients/{clientId}/contacts', { params: { path: { clientId } }, body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: contactsQuery(clientId).queryKey }),
  })
}

export function useChangeContact(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, ...body }: components['schemas']['ChangeContactRequest'] & { id: string }) => {
      await api.PATCH('/api/contacts/{id}', { params: { path: { id } }, body })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: contactsQuery(clientId).queryKey }),
  })
}

export function useRemoveContact(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/contacts/{id}', { params: { path: { id } } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: contactsQuery(clientId).queryKey }),
  })
}

export type PortalUser = components['schemas']['PortalUser']

export const portalUsersQuery = (clientId: string) =>
  queryOptions({
    queryKey: ['clients', clientId, 'portal-users'],
    queryFn: async () => (await api.GET('/api/clients/{clientId}/portal-users', { params: { path: { clientId } } })).data ?? [],
  })

export const portalRolesQuery = queryOptions({
  queryKey: ['clients', 'portal-roles'],
  queryFn: async () => (await api.GET('/api/clients/portal-roles')).data ?? [],
})

export function useInvitePortalUser(clientId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['InvitePersonRequest']) =>
      (await api.POST('/api/clients/{clientId}/portal-users', { params: { path: { clientId } }, body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: portalUsersQuery(clientId).queryKey }),
  })
}

export const statusTone = { Prospect: 'accent', Active: 'ok', Former: 'neutral' } as const
