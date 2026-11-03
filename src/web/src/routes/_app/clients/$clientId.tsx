import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { clientQuery } from '@/features/clients/api'
import { ClientPage } from '@/features/clients/ClientPage'

export const Route = createFileRoute('/_app/clients/$clientId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'clients.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(clientQuery(params.clientId)),
  component: function ClientRoute() {
    const { clientId } = Route.useParams()
    return <ClientPage clientId={clientId} />
  },
})
