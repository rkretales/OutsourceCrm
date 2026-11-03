import { CompanyDate } from '@/components/CompanyDate'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useCan } from '@/features/auth/permissions'
import { clientOptionsQuery } from '@/features/clients/api'
import { priorityTone, requestsQuery, statusLabel, statusTone, useRaiseRequest, type RequestListItem } from './api'
import { RaiseRequestDialog } from './RaiseRequestForm'
import { UrgentSla } from './Sla'

export function RequestsPage() {
  const canManage = useCan('requests.manage')
  const [page, setPage] = useState(1)
  const [show, setShow] = useState<'open' | 'all'>('open')
  const { data, isPending } = useQuery(requestsQuery(page, show === 'open'))
  const { data: clients = [] } = useQuery({ ...clientOptionsQuery, enabled: canManage })
  const raise = useRaiseRequest()
  const [raising, setRaising] = useState(false)

  const columns: Column<RequestListItem>[] = [
    {
      header: 'Request',
      cell: (r) => (
        <Link to="/requests/$requestId" params={{ requestId: r.id }} className="font-medium text-ink hover:text-accent hover:underline">
          {r.title}
        </Link>
      ),
    },
    { header: 'Client', cell: (r) => r.clientName },
    { header: 'Priority', cell: (r) => <Badge tone={priorityTone[r.priority]}>{r.priority}</Badge> },
    { header: 'Status', cell: (r) => <Badge tone={statusTone[r.status]}>{statusLabel[r.status]}</Badge> },
    { header: 'SLA', cell: (r) => <UrgentSla firstResponse={r.firstResponse} resolution={r.resolution} /> },
    { header: 'Assignee', cell: (r) => r.assignee?.displayName ?? <span className="text-muted">Unassigned</span> },
    { header: 'Raised', cell: (r) => <CompanyDate instant={r.createdAt} /> },
  ]

  return (
    <>
      <PageHeader
        title="Requests"
        description="What clients have asked for, most urgent first. SLA time runs around the clock and pauses while waiting on the client."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setRaising(true)}>
              New request
            </Button>
          )
        }
      />
      <div className="mb-3">
        <SegmentedControl
          label="Show"
          options={[
            { value: 'open', label: 'Unfinished' },
            { value: 'all', label: 'All' },
          ]}
          value={show}
          onChange={(next) => {
            setShow(next as 'open' | 'all')
            setPage(1)
          }}
        />
      </div>
      <DataTable
        label="Requests"
        columns={columns}
        rows={data?.items}
        rowKey={(r) => r.id}
        isLoading={isPending}
        empty="No requests here."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {raising && (
        <RaiseRequestDialog
          clients={clients.filter((c) => c.status !== 'Former').map((c) => ({ value: c.id, label: c.name }))}
          onRaise={async (request) => {
            await raise.mutateAsync(request)
          }}
          onClose={() => setRaising(false)}
        />
      )}
    </>
  )
}
