import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

export type User = components['schemas']['UserResponse']
export type Role = components['schemas']['RoleResponse']
export type InvitedUser = components['schemas']['InviteUserResponse']

export const usersQuery = queryOptions({
  queryKey: ['users'],
  queryFn: async () => (await api.GET('/api/users')).data ?? [],
})

export const rolesQuery = queryOptions({
  queryKey: ['roles'],
  queryFn: async () => (await api.GET('/api/roles')).data ?? [],
})

export function useInviteUser() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['InviteUserRequest']) => (await api.POST('/api/users', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: usersQuery.queryKey }),
  })
}

export function useChangeUser() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, ...body }: { id: string } & components['schemas']['ChangeUserRequest']) => {
      await api.PATCH('/api/users/{id}', { params: { path: { id } }, body })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: usersQuery.queryKey }),
  })
}

export function useReissueInvitation() {
  return useMutation({
    mutationFn: async (id: string) => (await api.POST('/api/users/{id}/invitation', { params: { path: { id } } })).data!,
  })
}

export function useAcceptInvitation() {
  return useMutation({
    mutationFn: async ({ token, password }: { token: string; password: string }) => {
      await api.POST('/api/invitations/{token}/accept', { params: { path: { token } }, body: { password } })
    },
  })
}
