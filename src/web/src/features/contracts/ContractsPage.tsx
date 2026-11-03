import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/Badge'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { formatDate } from '@/lib/format'
import { contractStatusTone, contractsQuery, contractTitle, type ContractListItem } from './api'

const columns: Column<ContractListItem>[] = [
  {
    header: 'Contract',
    cell: (c) => (
      <Link to="/contracts/$contractId" params={{ contractId: c.id }} className="font-medium text-ink hover:text-accent hover:underline">
        {contractTitle(c)}
      </Link>
    ),
  },
  { header: 'Client', cell: (c) => c.clientName },
  {
    header: 'Status',
    cell: (c) => <Badge tone={contractStatusTone[c.status]}>{c.status}</Badge>,
  },
  { header: 'Start', cell: (c) => formatDate(c.startDate) },
  {
    header: 'End',
    cell: (c) => (c.endDate ? formatDate(c.endDate) : <span className="text-muted">Open-ended</span>),
  },
  {
    header: 'Renewal',
    cell: (c) => (c.autoRenew ? 'Automatic' : <span className="text-muted">Manual</span>),
  },
]

/** Every contract the user can see, newest first. New contracts are made from the client's page. */
export function ContractsPage({ page, onPageChange }: { page: number; onPageChange: (page: number) => void }) {
  const { data, isPending } = useQuery(contractsQuery({ page }))
  return (
    <>
      <PageHeader title="Contracts" description="Agreements with clients: their terms, renewal and rate cards. Open a client to add one." />
      <DataTable
        label="Contracts"
        columns={columns}
        rows={data?.items}
        rowKey={(c) => c.id}
        isLoading={isPending}
        empty="No contracts yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={onPageChange} />}
    </>
  )
}
