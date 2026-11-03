import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { RolesPage } from '@/features/roles/RolesPage'

export const Route = createFileRoute('/_app/settings/roles')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'admin.roles'),
  component: RolesPage,
})
