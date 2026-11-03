import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { portalInvoiceQuery } from '@/features/invoices/api'
import { PortalInvoicePage } from '@/features/portal/PortalInvoicePage'

export const Route = createFileRoute('/portal/invoices/$invoiceId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.invoices.view', '/portal'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(portalInvoiceQuery(params.invoiceId)),
  component: function PortalInvoiceRoute() {
    const { invoiceId } = Route.useParams()
    return <PortalInvoicePage invoiceId={invoiceId} />
  },
})
