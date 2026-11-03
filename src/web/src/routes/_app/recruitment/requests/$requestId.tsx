import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { requestQuery } from '@/features/recruitment/api'
import { RequestPage } from '@/features/recruitment/RequestPage'

export const Route = createFileRoute('/_app/recruitment/requests/$requestId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'recruitment.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(requestQuery(params.requestId)),
  component: function RequestRoute() {
    const { requestId } = Route.useParams()
    return <RequestPage requestId={requestId} />
  },
})
