import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { formatDate } from '@/lib/format'
import { benchQuery, type BenchEntry } from './api'

const columns: Column<BenchEntry>[] = [
  {
    header: 'Name',
    cell: (b) => (
      <Link to="/staff/$staffId" params={{ staffId: b.staffMemberId }} className="font-medium text-ink hover:text-accent hover:underline">
        {b.fullName}
      </Link>
    ),
  },
  { header: 'On the bench', align: 'right', cell: (b) => `${b.daysOnBench} ${b.daysOnBench === 1 ? 'day' : 'days'}` },
  {
    header: 'Since',
    cell: (b) => (b.lastDeploymentEnded ? `Last placement ended ${formatDate(b.lastDeploymentEnded)}` : `Hired ${formatDate(b.hiredOn)}`),
  },
  { header: 'Email', cell: (b) => <span className="text-muted">{b.email}</span> },
]

/** People with no current placement, longest-waiting first: the first to put forward for new requests. */
export function BenchPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(benchQuery(page))
  return (
    <>
      <PageHeader title="Bench" description="Staff with no current placement. Put them forward before hiring someone new." />
      <DataTable
        label="Bench"
        columns={columns}
        rows={data?.items}
        rowKey={(b) => b.staffMemberId}
        isLoading={isPending}
        empty="Everyone is placed."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
    </>
  )
}
