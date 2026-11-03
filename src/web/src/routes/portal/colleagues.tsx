import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { ColleaguesPage } from '@/features/portal/ColleaguesPage'

export const Route = createFileRoute('/portal/colleagues')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.users.manage', '/portal'),
  component: ColleaguesPage,
})
