import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { useMe } from '@/features/auth/session'
import { monthLabel, portalInvoicesQuery, type InvoiceListItem } from '@/features/invoices/api'
import { InvoiceStatusBadge } from '@/features/invoices/InvoiceStatusBadge'
import { formatDate, formatMoney } from '@/lib/format'

/** The client's invoices: what they owe, when it is due, and what they have paid. */
export function PortalInvoicesPage() {
  const { company } = useMe()
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(portalInvoicesQuery(page))
  const columns: Column<InvoiceListItem>[] = [
    {
      header: 'Invoice',
      cell: (i) => (
        <Link
          to="/portal/invoices/$invoiceId"
          params={{ invoiceId: i.id }}
          className="font-medium text-ink hover:text-accent hover:underline"
        >
          {i.number}
        </Link>
      ),
    },
    { header: 'Month', cell: (i) => monthLabel(i.month) },
    { header: 'Status', cell: (i) => <InvoiceStatusBadge status={i.status} isOverdue={i.isOverdue} /> },
    { header: 'Due', cell: (i) => formatDate(i.dueOn) },
    { header: 'Total', align: 'right', cell: (i) => formatMoney(i.total, company.currency) },
  ]
  return (
    <>
      <PageHeader title="Invoices" description="Invoices for your team's work, newest first." />
      <DataTable
        label="Invoices"
        columns={columns}
        rows={data?.items}
        rowKey={(i) => i.id}
        isLoading={isPending}
        empty="No invoices yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
    </>
  )
}
