import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { ActionMenu } from '@/components/ui/ActionMenu'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Select } from '@/components/ui/Select'
import { useCan } from '@/features/auth/permissions'
import { teamOptionsQuery } from '@/features/clients/api'
import {
  categoryLabel,
  nextStatuses,
  priorityTone,
  requestQuery,
  statusLabel,
  statusTone,
  useChangeRequest,
  useMoveRequest,
  useReply,
  type RequestPriority,
  type RequestStatus,
} from './api'
import { SlaDetail } from './Sla'
import { ReplyForm, Thread } from './Thread'

export function RequestPage({ requestId }: { requestId: string }) {
  const { data: request } = useSuspenseQuery(requestQuery(requestId))
  const canManage = useCan('requests.manage')
  const { data: people = [] } = useQuery({ ...teamOptionsQuery, enabled: canManage })
  const move = useMoveRequest(requestId)
  const change = useChangeRequest(requestId)
  const reply = useReply(requestId)
  const failure = move.error ?? change.error

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/requests" className="hover:text-ink hover:underline">
          Requests
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{request.title}</h1>
        <Badge tone={statusTone[request.status]}>{statusLabel[request.status]}</Badge>
        <Badge tone={priorityTone[request.priority]}>{request.priority}</Badge>
        {canManage && nextStatuses[request.status].length > 0 && (
          <span className="ml-auto">
            <ActionMenu
              label="Move to"
              items={nextStatuses[request.status].map((s) => ({ id: s, label: statusLabel[s] }))}
              onAction={(status) => move.mutate(status as RequestStatus)}
            />
          </span>
        )}
      </div>
      {failure && <Alert>{failure.message}</Alert>}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="lg:col-span-2">
          <Thread messages={request.messages} />
          {canManage && request.status !== 'Closed' && (
            <ReplyForm
              allowInternal
              isPending={reply.isPending}
              onSend={async (body, internalNote) => {
                await reply.mutateAsync({ body, internalNote })
              }}
            />
          )}
        </div>
        <aside aria-label="Request details" className="flex flex-col gap-4 rounded-lg border border-line bg-surface p-5 text-sm">
          <dl className="grid grid-cols-[7rem_1fr] gap-y-2">
            <dt className="text-muted">Client</dt>
            <dd>{request.clientName}</dd>
            <dt className="text-muted">Category</dt>
            <dd>{categoryLabel[request.category]}</dd>
          </dl>
          <div className="grid grid-cols-2 gap-4">
            <SlaDetail label="Response" sla={request.firstResponse} paused={request.status === 'WaitingOnClient'} />
            <SlaDetail label="Resolution" sla={request.resolution} paused={request.status === 'WaitingOnClient'} />
          </div>
          {canManage && (
            <>
              <Select
                label="Priority"
                value={request.priority}
                onChange={(priority) =>
                  priority !== request.priority && change.mutate({ priority: priority as RequestPriority, unassign: false })
                }
                options={['P1', 'P2', 'P3', 'P4'].map((p) => ({ value: p, label: p }))}
              />
              <Select
                label="Assignee"
                value={request.assignee?.id ?? null}
                placeholder="Unassigned"
                onChange={(assigneeId) => change.mutate({ assigneeId, unassign: false })}
                options={people.map((p) => ({ value: p.id, label: p.displayName }))}
              />
            </>
          )}
        </aside>
      </div>
    </>
  )
}
