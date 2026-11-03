import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { invoiceQuery } from '@/features/invoices/api'
import { InvoicePage } from '@/features/invoices/InvoicePage'

export const Route = createFileRoute('/_app/invoices/$invoiceId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'invoices.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(invoiceQuery(params.invoiceId)),
  component: function InvoiceRoute() {
    const { invoiceId } = Route.useParams()
    return <InvoicePage invoiceId={invoiceId} />
  },
})
