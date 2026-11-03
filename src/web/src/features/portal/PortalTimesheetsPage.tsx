import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { dayNames, portalTimesheetsQuery, useDecideTimesheet, type Timesheet } from '@/features/timesheets/api'
import { HoursCell, TimesheetStatusCell } from '@/features/timesheets/TimesheetStatusCell'
import { formatDate } from '@/lib/format'

/** Weeks sent to the client: approve them, or send them back with what needs correcting. */
export function PortalTimesheetsPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(portalTimesheetsQuery(page))
  const decide = useDecideTimesheet()
  const [rejecting, setRejecting] = useState<Timesheet | null>(null)
  // The row being decided, so neither of its buttons can be pressed again until the answer is back.
  const busyId = decide.isPending ? decide.variables?.id : rejecting?.id

  const columns: Column<Timesheet>[] = [
    { header: 'Week', cell: (t) => <span className="font-medium">{formatDate(t.weekStart)}</span> },
    { header: 'Person', cell: (t) => `${t.staffName} · ${t.roleTitle}` },
    {
      header: 'Days',
      cell: (t) => (
        <span className="text-xs text-muted tabular-nums">
          {t.hours
            .map((h, i) => (h ? `${dayNames[i]} ${h}` : null))
            .filter(Boolean)
            .join(', ')}
        </span>
      ),
    },
    { header: 'Hours', align: 'right', cell: (t) => <HoursCell timesheet={t} /> },
    { header: 'Status', cell: (t) => <TimesheetStatusCell timesheet={t} /> },
    {
      header: 'Decision',
      srOnlyHeader: true,
      align: 'right',
      cell: (t) =>
        t.status === 'Submitted' && (
          <span className="flex justify-end gap-1">
            <Button
              size="sm"
              variant="primary"
              aria-label={`Approve ${t.staffName}, week of ${formatDate(t.weekStart)}`}
              isDisabled={busyId === t.id}
              onPress={() => decide.mutate({ id: t.id, decision: 'approve' })}
            >
              Approve
            </Button>
            <Button
              size="sm"
              aria-label={`Reject ${t.staffName}, week of ${formatDate(t.weekStart)}`}
              isDisabled={busyId === t.id}
              onPress={() => setRejecting(t)}
            >
              Reject
            </Button>
          </span>
        ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Timesheets"
        description="Hours your team has logged. A week you have not answered within a few days is deemed approved."
      />
      {decide.error && <Alert>{decide.error.message}</Alert>}
      <DataTable
        label="Timesheets"
        columns={columns}
        rows={data?.items}
        rowKey={(t) => t.id}
        isLoading={isPending}
        empty="No timesheets to review."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {rejecting && <RejectDialog timesheet={rejecting} onClose={() => setRejecting(null)} />}
    </>
  )
}

const schema = z.object({ comment: z.string().trim().min(1, 'Say what needs correcting.').max(500) })

function RejectDialog({ timesheet, onClose }: { timesheet: Timesheet; onClose: () => void }) {
  const decide = useDecideTimesheet()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(schema), defaultValues: { comment: '' } })

  const submit = handleSubmit(async ({ comment }) => {
    setFailure(null)
    try {
      await decide.mutateAsync({ id: timesheet.id, decision: 'reject', comment })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['comment'], setError) || null)
    }
  })

  return (
    <Dialog title={`Reject ${timesheet.staffName}'s week`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">The week goes back to be corrected and resubmitted.</p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="comment" label="Comment" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="danger" isDisabled={decide.isPending}>
            Reject
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
