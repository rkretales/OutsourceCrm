import { CompanyDate } from '@/components/CompanyDate'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { MetricStrip } from '@/components/ui/MetricStrip'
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
  const navigate = useNavigate()
  const items = data?.items ?? []
  const unfinished = items.filter((r) => r.status !== 'Resolved' && r.status !== 'Closed')
  const urgent = (r: RequestListItem) => {
    const answered = r.firstResponse.state === 'Met' || r.firstResponse.state === 'Missed'
    const sla = answered ? r.resolution : r.firstResponse
    return sla.state === 'AtRisk' || sla.state === 'Breached'
  }
  const atRisk = unfinished.filter(urgent).length
  const waiting = items.filter((r) => r.status === 'WaitingOnClient').length
  const scope = data != null && data.total > items.length ? 'On this page' : undefined

  const columns: Column<RequestListItem>[] = [
    {
      header: 'Request',
      headerClassName: 'px-3',
      cellClassName: 'px-3',
      cell: (r) => (
        <Link
          to="/requests/$requestId"
          params={{ requestId: r.id }}
          title={r.title}
          className="line-clamp-2 min-w-56 max-w-sm leading-snug font-medium whitespace-normal text-ink underline-offset-2 transition-colors group-hover:text-accent group-hover:underline hover:text-accent hover:underline"
        >
          {r.title}
        </Link>
      ),
    },
    {
      header: 'Client',
      headerClassName: 'px-3',
      cellClassName: 'px-3 whitespace-nowrap',
      cell: (r) => (
        <span title={r.clientName} className="block max-w-36 truncate whitespace-nowrap">
          {r.clientName}
        </span>
      ),
    },
    {
      header: 'Priority',
      headerClassName: 'px-2.5',
      cellClassName: 'px-2.5 whitespace-nowrap',
      cell: (r) => <Badge tone={priorityTone[r.priority]}>{r.priority}</Badge>,
    },
    {
      header: 'Status',
      headerClassName: 'px-2.5',
      cellClassName: 'px-2.5 whitespace-nowrap',
      cell: (r) => <Badge tone={statusTone[r.status]}>{statusLabel[r.status]}</Badge>,
    },
    {
      header: 'SLA',
      headerClassName: 'px-3',
      cellClassName: 'px-3 whitespace-nowrap',
      cell: (r) => <UrgentSla firstResponse={r.firstResponse} resolution={r.resolution} paused={r.status === 'WaitingOnClient'} />,
    },
    {
      header: 'Assignee',
      headerClassName: 'px-2.5',
      cellClassName: 'px-2.5 whitespace-nowrap',
      cell: (r) =>
        r.assignee ? (
          <span title={r.assignee.displayName} className="block max-w-32 truncate whitespace-nowrap">
            {r.assignee.displayName}
          </span>
        ) : (
          <span className="whitespace-nowrap text-muted">Unassigned</span>
        ),
    },
    {
      header: 'Raised',
      headerClassName: 'px-2.5',
      cellClassName: 'px-2.5 whitespace-nowrap',
      cell: (r) => <CompanyDate instant={r.createdAt} compact />,
    },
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
      {data && (
        <MetricStrip
          label="Request summary"
          metrics={[
            { label: 'Open', value: unfinished.length, icon: 'inbox', tone: 'info', hint: scope ?? 'Not yet resolved' },
            {
              label: 'At risk or breached',
              value: atRisk,
              icon: 'alert',
              tone: atRisk > 0 ? 'danger' : 'default',
              hint: scope ?? 'Against the SLA in force',
            },
            { label: 'Waiting on client', value: waiting, icon: 'pause', tone: waiting > 0 ? 'warn' : 'default', hint: scope ?? 'SLA clock paused' },
          ]}
        />
      )}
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
        total={data?.total}
        noun="requests"
        onRowClick={(r) => navigate({ to: '/requests/$requestId', params: { requestId: r.id } })}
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
