import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { dealQuery } from '@/features/pipeline/api'
import { DealPage } from '@/features/pipeline/DealPage'

export const Route = createFileRoute('/_app/deals/$dealId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'pipeline.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(dealQuery(params.dealId)),
  component: function DealRoute() {
    const { dealId } = Route.useParams()
    return <DealPage dealId={dealId} />
  },
})
