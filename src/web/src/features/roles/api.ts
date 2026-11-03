import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { rolesQuery } from '@/features/users/api'

export type Permission = components['schemas']['Permission']
export type CreateRole = components['schemas']['CreateRoleRequest']
export type ChangeRole = components['schemas']['ChangeRoleRequest']

export const permissionsQuery = queryOptions({
  queryKey: ['permissions'],
  staleTime: Infinity,
  queryFn: async () => (await api.GET('/api/permissions')).data ?? [],
})

function useInvalidateRoles() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: rolesQuery.queryKey })
}

export function useCreateRole() {
  const invalidate = useInvalidateRoles()
  return useMutation({
    mutationFn: async (body: CreateRole) => (await api.POST('/api/roles', { body })).data!,
    onSuccess: invalidate,
  })
}

export function useChangeRole() {
  const invalidate = useInvalidateRoles()
  return useMutation({
    mutationFn: async ({ id, ...body }: ChangeRole & { id: string }) => {
      await api.PUT('/api/roles/{id}', { params: { path: { id } }, body })
    },
    onSuccess: invalidate,
  })
}

export function useDeleteRole() {
  const invalidate = useInvalidateRoles()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/roles/{id}', { params: { path: { id } } })
    },
    onSuccess: invalidate,
  })
}
