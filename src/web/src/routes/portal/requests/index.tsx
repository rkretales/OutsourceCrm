import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalRequestsPage } from '@/features/portal/PortalRequestsPage'

export const Route = createFileRoute('/portal/requests/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.requests.manage', '/portal'),
  component: PortalRequestsPage,
})
