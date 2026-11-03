import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalRequestPage } from '@/features/portal/PortalRequestPage'
import { portalRequestQuery } from '@/features/requests/api'

export const Route = createFileRoute('/portal/requests/$requestId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.requests.manage', '/portal'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(portalRequestQuery(params.requestId)),
  component: function PortalRequestRoute() {
    const { requestId } = Route.useParams()
    return <PortalRequestPage requestId={requestId} />
  },
})
