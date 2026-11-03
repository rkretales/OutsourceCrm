import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { requestQuery } from '@/features/requests/api'
import { RequestPage } from '@/features/requests/RequestPage'

export const Route = createFileRoute('/_app/requests/$requestId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'requests.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(requestQuery(params.requestId)),
  component: function RequestRoute() {
    const { requestId } = Route.useParams()
    return <RequestPage requestId={requestId} />
  },
})
