import { CompanyDate } from '@/components/CompanyDate'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import {
  portalRequestsQuery,
  priorityTone,
  statusLabel,
  statusTone,
  useRaisePortalRequest,
  type RequestListItem,
} from '@/features/requests/api'
import { RaiseRequestDialog } from '@/features/requests/RaiseRequestForm'

const columns: Column<RequestListItem>[] = [
  {
    header: 'Request',
    cell: (r) => (
      <Link
        to="/portal/requests/$requestId"
        params={{ requestId: r.id }}
        className="font-medium text-ink hover:text-accent hover:underline"
      >
        {r.title}
      </Link>
    ),
  },
  { header: 'Priority', cell: (r) => <Badge tone={priorityTone[r.priority]}>{r.priority}</Badge> },
  { header: 'Status', cell: (r) => <Badge tone={statusTone[r.status]}>{statusLabel[r.status]}</Badge> },
  { header: 'Raised', cell: (r) => <CompanyDate instant={r.createdAt} /> },
]

/** The client's requests to the company, and raising new ones. */
export function PortalRequestsPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(portalRequestsQuery(page))
  const raise = useRaisePortalRequest()
  const [raising, setRaising] = useState(false)
  return (
    <>
      <PageHeader
        title="Requests"
        description="Ask your account team for anything: staff issues, replacements, billing questions."
        actions={
          <Button variant="primary" onPress={() => setRaising(true)}>
            New request
          </Button>
        }
      />
      <DataTable
        label="Requests"
        columns={columns}
        rows={data?.items}
        rowKey={(r) => r.id}
        isLoading={isPending}
        empty="No requests yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {raising && (
        <RaiseRequestDialog
          onRaise={async ({ title, category, priority, body }) => {
            await raise.mutateAsync({ title, category, priority, body })
          }}
          onClose={() => setRaising(false)}
        />
      )}
    </>
  )
}
