import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalInvoicesPage } from '@/features/portal/PortalInvoicesPage'

export const Route = createFileRoute('/portal/invoices/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.invoices.view', '/portal'),
  component: PortalInvoicesPage,
})
