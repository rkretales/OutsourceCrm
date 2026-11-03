import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalTeamPage } from '@/features/portal/PortalTeamPage'

export const Route = createFileRoute('/portal/team')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.team.view', '/portal'),
  component: PortalTeamPage,
})
