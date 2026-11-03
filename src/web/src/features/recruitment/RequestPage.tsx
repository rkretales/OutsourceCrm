import { CompanyDate } from '@/components/CompanyDate'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { ActionMenu } from '@/components/ui/ActionMenu'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { RadioGroup } from '@/components/ui/RadioGroup'
import { SearchField } from '@/components/ui/SearchField'
import { useCan } from '@/features/auth/permissions'
import { isoDatePattern } from '@/lib/format'
import { useDebouncedValue } from '@/lib/useDebouncedValue'
import {
  applicationsQuery,
  candidatesQuery,
  forwardStages,
  requestQuery,
  requestStatusLabel,
  requestStatusTone,
  stageLabel,
  stageTone,
  useApply,
  useCancelRequest,
  useCloseApplication,
  useHire,
  useMoveApplication,
  type Application,
} from './api'

type Closing = { application: Application; action: 'reject' | 'withdraw' }

export function RequestPage({ requestId }: { requestId: string }) {
  const { data: request } = useSuspenseQuery(requestQuery(requestId))
  const { data: applications, isPending } = useQuery(applicationsQuery(requestId))
  const canManage = useCan('recruitment.manage')
  const move = useMoveApplication()
  const cancel = useCancelRequest(requestId)
  const [adding, setAdding] = useState(false)
  const [hiring, setHiring] = useState<Application | null>(null)
  const [closing, setClosing] = useState<Closing | null>(null)
  const [cancelling, setCancelling] = useState(false)
  const isLive = request.status === 'Open' || request.status === 'AwaitingContract'

  const columns: Column<Application>[] = [
    {
      header: 'Candidate',
      cell: (a) => (
        <span>
          <span className="block font-medium">{a.candidateName}</span>
          <span className="block text-xs text-muted">{a.candidateHeadline ?? a.candidateEmail}</span>
        </span>
      ),
    },
    {
      header: 'Stage',
      cell: (a) => (
        <span className="flex flex-wrap items-center gap-1.5">
          <Badge tone={stageTone[a.stage]}>{stageLabel[a.stage]}</Badge>
          {a.clientApproved && a.stage !== 'Hired' && <Badge tone="ok">Client approved</Badge>}
          {a.reason && <span className="text-xs text-muted">{a.reason}</span>}
        </span>
      ),
    },
    { header: 'Updated', cell: (a) => <CompanyDate instant={a.stageChangedAt} /> },
    ...(canManage && isLive
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (a: Application) => (
              <ApplicationActions
                application={a}
                requestOpen={request.status === 'Open'}
                onHire={setHiring}
                onClose={setClosing}
                onMove={(stage) => move.mutate({ id: a.id, stage })}
              />
            ),
          },
        ]
      : []),
  ]

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/recruitment" className="hover:text-ink hover:underline">
          Headcount requests
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">
          {request.roleTitle} for {request.clientName}
        </h1>
        <Badge tone={requestStatusTone[request.status]}>{requestStatusLabel[request.status]}</Badge>
        {canManage && isLive && (
          <span className="ml-auto flex gap-2">
            <Button onPress={() => setCancelling(true)}>Cancel request</Button>
            <Button variant="primary" onPress={() => setAdding(true)}>
              Add candidate
            </Button>
          </span>
        )}
      </div>
      <p className="mb-4 text-sm text-muted">
        {request.hires} of {request.positions} hired.{' '}
        {request.status === 'AwaitingContract' && 'No offer can be made until the client’s contract has a rate for this role.'}
      </p>
      {move.error && <Alert>{move.error.message}</Alert>}
      {cancel.error && <Alert>{cancel.error.message}</Alert>}
      <DataTable
        label="Candidates"
        columns={columns}
        rows={applications}
        rowKey={(a) => a.id}
        isLoading={isPending}
        empty="No candidates yet."
      />

      {adding && (
        <AddCandidateDialog
          requestId={requestId}
          appliedIds={(applications ?? []).map((a) => a.candidateId)}
          onClose={() => setAdding(false)}
        />
      )}
      {hiring && <HireDialog application={hiring} onClose={() => setHiring(null)} />}
      {closing && <CloseDialog closing={closing} onClose={() => setClosing(null)} />}
      <ConfirmDialog
        title="Cancel request"
        isOpen={cancelling}
        onOpenChange={setCancelling}
        confirmLabel="Cancel request"
        isPending={cancel.isPending}
        onConfirm={() => cancel.mutate(undefined, { onSettled: () => setCancelling(false) })}
      >
        The client no longer needs these people. Every open application is withdrawn.
      </ConfirmDialog>
    </>
  )
}

function ApplicationActions({
  application,
  requestOpen,
  onHire,
  onClose,
  onMove,
}: {
  application: Application
  /** Offers and hires need an open request: not one awaiting a contract, filled or cancelled. */
  requestOpen: boolean
  onHire: (a: Application) => void
  onClose: (c: Closing) => void
  onMove: (stage: Application['stage']) => void
}) {
  const current = forwardStages.indexOf(application.stage as (typeof forwardStages)[number])
  if (current < 0) return null
  const later = forwardStages.slice(current + 1)
  return (
    <span className="flex justify-end gap-1">
      {application.stage === 'Offer' && requestOpen && (
        <Button size="sm" variant="primary" aria-label={`Hire ${application.candidateName}`} onPress={() => onHire(application)}>
          Hire
        </Button>
      )}
      <ActionMenu
        label="Move"
        aria-label={`Move ${application.candidateName}`}
        items={[
          ...later.map((stage) => ({
            id: stage,
            label: stage === 'Offer' ? offerLabel(application, requestOpen) : stageLabel[stage],
            isDisabled: stage === 'Offer' && (!application.clientApproved || !requestOpen),
          })),
          { id: 'reject', label: 'Reject…', separated: true },
          { id: 'withdraw', label: 'Withdraw…' },
        ]}
        onAction={(id) =>
          id === 'reject' || id === 'withdraw' ? onClose({ application, action: id }) : onMove(id as Application['stage'])
        }
      />
    </span>
  )
}

/** Finds a candidate by name or email, on the server, leaving out anyone already on this request. */
function AddCandidateDialog({ requestId, appliedIds, onClose }: { requestId: string; appliedIds: string[]; onClose: () => void }) {
  const [text, setText] = useState('')
  const search = useDebouncedValue(text)
  const { data, isFetching } = useQuery({ ...candidatesQuery(1, search), enabled: search.trim().length > 0 })
  const apply = useApply(requestId)
  const [chosen, setChosen] = useState<string | null>(null)
  const [failure, setFailure] = useState<string | null>(null)
  const matches = (data?.items ?? []).filter((c) => !appliedIds.includes(c.id))

  const submit = async () => {
    if (!chosen) {
      setFailure('Choose a candidate.')
      return
    }
    setFailure(null)
    try {
      await apply.mutateAsync(chosen)
      onClose()
    } catch (error) {
      setFailure(error instanceof Error ? error.message : 'Something went wrong. Try again.')
    }
  }

  return (
    <Dialog title="Add candidate" isOpen onOpenChange={(open) => !open && onClose()}>
      <div className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          Put an existing candidate forward. To add someone new, use{' '}
          <Link to="/recruitment/candidates" className="text-accent underline">
            Candidates
          </Link>
          .
        </p>
        {failure && <Alert>{failure}</Alert>}
        <SearchField label="Find a candidate" value={text} onChange={setText} />
        {search.trim() &&
          (isFetching && !data ? (
            <p className="text-sm text-muted">Searching…</p>
          ) : matches.length === 0 ? (
            <p className="text-sm text-muted">No candidates match, or they are already on this request.</p>
          ) : (
            <RadioGroup
              label="Candidate"
              value={chosen}
              onChange={setChosen}
              options={matches.map((c) => ({ value: c.id, label: c.fullName, description: c.headline ?? c.email }))}
            />
          ))}
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button variant="primary" onPress={submit} isDisabled={apply.isPending}>
            Add to request
          </Button>
        </div>
      </div>
    </Dialog>
  )
}

const hireSchema = z.object({ startDate: z.string().regex(isoDatePattern, 'Enter the agreed start date.') })

function HireDialog({ application, onClose }: { application: Application; onClose: () => void }) {
  const hire = useHire()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(hireSchema), defaultValues: { startDate: '' } })

  const submit = handleSubmit(async ({ startDate }) => {
    setFailure(null)
    try {
      await hire.mutateAsync({ id: application.id, startDate })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['startDate'], setError) || null)
    }
  })

  return (
    <Dialog title={`Hire ${application.candidateName}`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          They join the staff and are placed with the client from the start date. If they do not turn up, cancel the deployment and the
          position opens again.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="startDate" label="Start date" type="date" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={hire.isPending}>
            Hire
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

const closeSchema = z.object({ reason: z.string().trim().min(1, 'Give the reason.').max(500) })

function CloseDialog({ closing, onClose }: { closing: Closing; onClose: () => void }) {
  const close = useCloseApplication()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(closeSchema), defaultValues: { reason: '' } })
  const verb = closing.action === 'reject' ? 'Reject' : 'Withdraw'

  const submit = handleSubmit(async ({ reason }) => {
    setFailure(null)
    try {
      await close.mutateAsync({ id: closing.application.id, action: closing.action, reason })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['reason'], setError) || null)
    }
  })

  return (
    <Dialog title={`${verb} ${closing.application.candidateName}`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          {closing.action === 'reject' ? 'The company decided not to go ahead.' : 'The candidate stepped back.'} This cannot be undone.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="reason" label="Reason" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="danger" isDisabled={close.isPending}>
            {verb}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

/** A disabled menu item cannot show a tooltip to everyone, so the reason is part of its label. */
function offerLabel(application: Application, requestOpen: boolean) {
  if (!requestOpen) return 'Offer (request not open)'
  if (!application.clientApproved) return 'Offer (needs client approval)'
  return 'Offer'
}
