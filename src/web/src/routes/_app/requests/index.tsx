import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { RequestsPage } from '@/features/requests/RequestsPage'

export const Route = createFileRoute('/_app/requests/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'requests.view'),
  component: RequestsPage,
})
