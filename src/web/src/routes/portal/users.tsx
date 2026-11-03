import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalUsersPage } from '@/features/portal/PortalUsersPage'

export const Route = createFileRoute('/portal/users')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.users.manage', '/portal'),
  component: PortalUsersPage,
})
