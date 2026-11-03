import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { ClientsPage } from '@/features/clients/ClientsPage'

export const Route = createFileRoute('/_app/clients/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'clients.view'),
  component: ClientsPage,
})
