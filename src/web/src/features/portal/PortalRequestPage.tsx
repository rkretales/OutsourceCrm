import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/Badge'
import { portalRequestQuery, priorityTone, statusLabel, statusTone, usePortalReply } from '@/features/requests/api'
import { ReplyForm, Thread } from '@/features/requests/Thread'

export function PortalRequestPage({ requestId }: { requestId: string }) {
  const { data: request } = useSuspenseQuery(portalRequestQuery(requestId))
  const reply = usePortalReply(requestId)
  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/portal/requests" className="hover:text-ink hover:underline">
          Requests
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{request.title}</h1>
        <Badge tone={statusTone[request.status]}>{statusLabel[request.status]}</Badge>
        <Badge tone={priorityTone[request.priority]}>{request.priority}</Badge>
      </div>
      {request.status === 'WaitingOnClient' && (
        <p className="mb-4 rounded-md border border-warn/40 bg-warn-soft px-3 py-2 text-sm">Your account team is waiting for your reply.</p>
      )}
      <Thread messages={request.messages} />
      {request.status !== 'Closed' && (
        <ReplyForm
          allowInternal={false}
          isPending={reply.isPending}
          onSend={async (body) => {
            await reply.mutateAsync(body)
          }}
        />
      )}
    </>
  )
}
