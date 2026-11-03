import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { UsersPage } from '@/features/users/UsersPage'

export const Route = createFileRoute('/_app/settings/users')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'admin.users'),
  component: UsersPage,
})
