import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useMe } from '@/features/auth/session'
import { portalInvoiceQuery } from '@/features/invoices/api'
import { InvoiceView } from '@/features/invoices/InvoiceView'

export function PortalInvoicePage({ invoiceId }: { invoiceId: string }) {
  const { data: invoice } = useSuspenseQuery(portalInvoiceQuery(invoiceId))
  const { company } = useMe()
  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/portal/invoices" className="hover:text-ink hover:underline">
          Invoices
        </Link>
      </nav>
      <InvoiceView invoice={invoice} currency={company.currency} />
    </>
  )
}
