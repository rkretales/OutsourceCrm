import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { ConfirmDialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { stageLabel, stageTone } from '@/features/recruitment/api'
import { portalCandidatesQuery, useDecideCandidate, type PortalCandidate } from './recruitmentApi'

/** Candidates the company has submitted to the client, to approve for an offer or decline. */
export function PortalCandidatesPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(portalCandidatesQuery(page))
  const decide = useDecideCandidate()
  const [declining, setDeclining] = useState<PortalCandidate | null>(null)
  const awaitsDecision = (c: PortalCandidate) => !c.clientApproved && (c.stage === 'SubmittedToClient' || c.stage === 'ClientInterview')

  const columns: Column<PortalCandidate>[] = [
    {
      header: 'Candidate',
      cell: (c) => (
        <span>
          <span className="block font-medium">{c.candidateName}</span>
          {c.candidateHeadline && <span className="block text-xs text-muted">{c.candidateHeadline}</span>}
        </span>
      ),
    },
    { header: 'Role', cell: (c) => c.roleTitle },
    {
      header: 'Status',
      cell: (c) =>
        c.reason ? (
          <Badge tone="neutral">{c.reason}</Badge>
        ) : c.clientApproved && c.stage !== 'Hired' ? (
          <Badge tone="ok">Approved</Badge>
        ) : (
          <Badge tone={stageTone[c.stage]}>{stageLabel[c.stage]}</Badge>
        ),
    },
    {
      header: 'Decision',
      srOnlyHeader: true,
      align: 'right',
      cell: (c) =>
        awaitsDecision(c) && (
          <span className="flex justify-end gap-1">
            <Button
              size="sm"
              variant="primary"
              aria-label={`Approve ${c.candidateName}`}
              isDisabled={decide.isPending}
              onPress={() => decide.mutate({ id: c.applicationId, decision: 'approve' })}
            >
              Approve
            </Button>
            <Button size="sm" aria-label={`Decline ${c.candidateName}`} isDisabled={decide.isPending} onPress={() => setDeclining(c)}>
              Decline
            </Button>
          </span>
        ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Candidates"
        description="People put forward for your requests. Approve a candidate to let the company make an offer."
      />
      {decide.error && <Alert>{decide.error.message}</Alert>}
      <DataTable
        label="Candidates"
        columns={columns}
        rows={data?.items}
        rowKey={(c) => c.applicationId}
        isLoading={isPending}
        empty="No candidates submitted yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      <ConfirmDialog
        title="Decline candidate"
        isOpen={declining !== null}
        onOpenChange={(open) => !open && setDeclining(null)}
        confirmLabel="Decline"
        isPending={decide.isPending}
        onConfirm={() =>
          declining && decide.mutate({ id: declining.applicationId, decision: 'decline' }, { onSettled: () => setDeclining(null) })
        }
      >
        Decline {declining?.candidateName}? They will not be put forward for this request again.
      </ConfirmDialog>
    </>
  )
}
