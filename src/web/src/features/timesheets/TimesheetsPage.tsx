import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { ApiError } from '@/api/client'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { useCan } from '@/features/auth/permissions'
import { formatDate, isoDatePattern } from '@/lib/format'
import {
  aMonthAgo,
  dayNames,
  hourlyDeploymentsQuery,
  parseHours,
  timesheetsQuery,
  useChangeTimesheet,
  useCreateTimesheet,
  useSubmitTimesheet,
  type Timesheet,
} from './api'
import { HoursCell, TimesheetStatusCell } from './TimesheetStatusCell'

export function TimesheetsPage() {
  const canManage = useCan('timesheets.manage')
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(timesheetsQuery(page))
  const submit = useSubmitTimesheet()
  const [editing, setEditing] = useState<Timesheet | 'new' | null>(null)

  const columns: Column<Timesheet>[] = [
    { header: 'Week', cell: (t) => <span className="font-medium">{formatDate(t.weekStart)}</span> },
    { header: 'Staff', cell: (t) => t.staffName },
    { header: 'Client', cell: (t) => `${t.clientName} · ${t.roleTitle}` },
    { header: 'Hours', align: 'right', cell: (t) => <HoursCell timesheet={t} /> },
    { header: 'Status', cell: (t) => <TimesheetStatusCell timesheet={t} /> },
    ...(canManage
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (t: Timesheet) =>
              (t.status === 'Draft' || t.status === 'Rejected') && (
                <span className="flex justify-end gap-1">
                  <Button
                    size="sm"
                    variant="quiet"
                    aria-label={`Edit week of ${formatDate(t.weekStart)} for ${t.staffName}`}
                    onPress={() => setEditing(t)}
                  >
                    {t.status === 'Rejected' ? 'Correct' : 'Edit'}
                  </Button>
                  {t.status === 'Draft' && (
                    <Button
                      size="sm"
                      aria-label={`Submit week of ${formatDate(t.weekStart)} for ${t.staffName}`}
                      isDisabled={submit.isPending}
                      onPress={() => submit.mutate(t.id)}
                    >
                      Submit
                    </Button>
                  )}
                </span>
              ),
          },
        ]
      : []),
  ]

  return (
    <>
      <PageHeader
        title="Timesheets"
        description="Weekly hours for staff billed by the hour. A week the client leaves unanswered is deemed approved after the company's set number of days."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setEditing('new')}>
              New timesheet
            </Button>
          )
        }
      />
      {submit.error && <Alert>{submit.error.message}</Alert>}
      <DataTable
        label="Timesheets"
        columns={columns}
        rows={data?.items}
        rowKey={(t) => t.id}
        isLoading={isPending}
        empty="No timesheets yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {editing && <TimesheetDialog timesheet={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

const hoursField = z
  .string()
  .regex(/^\s*(\d{0,2}([.,]\d{0,2})?)\s*$/, 'Hours, such as 7.5.')
  .refine((v) => parseHours(v) <= 24, 'At most 24.')

const schema = z.object({
  deploymentId: z.string().min(1, 'Choose whose week this is.'),
  weekStart: z
    .string()
    .regex(isoDatePattern, 'Enter the Monday the week starts.')
    .refine((v) => new Date(`${v}T00:00:00Z`).getUTCDay() === 1, 'A timesheet week starts on a Monday.'),
  hours: z.array(hoursField).length(7),
})

/** Enters a new week of hours, or edits a draft or rejected one. Saving keeps it as a draft; submitting is a separate step. */
function TimesheetDialog({ timesheet, onClose }: { timesheet?: Timesheet; onClose: () => void }) {
  const { data: deployments = [] } = useQuery({ ...hourlyDeploymentsQuery(aMonthAgo()), enabled: !timesheet })
  const create = useCreateTimesheet()
  const change = useChangeTimesheet()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: {
      deploymentId: timesheet?.deploymentId ?? '',
      weekStart: timesheet?.weekStart ?? '',
      hours: (timesheet?.hours ?? [0, 0, 0, 0, 0, 0, 0]).map(String),
    },
  })

  const typed = useWatch({ control, name: 'hours' })
  const total = typed.reduce((sum, value) => sum + (Number.isFinite(parseHours(value)) ? parseHours(value) : 0), 0)

  const submit = handleSubmit(async ({ deploymentId, weekStart, hours }) => {
    setFailure(null)
    const numbers = hours.map(parseHours)
    try {
      if (timesheet) await change.mutateAsync({ id: timesheet.id, hours: numbers })
      else await create.mutateAsync({ deploymentId, weekStart, hours: numbers })
      onClose()
    } catch (error) {
      const fields = ['deploymentId', 'weekStart', ...dayNames.map((_, i) => `hours.${i}` as const)] as const
      setFailure(applyServerErrors(withFormDayNames(error), [...fields], setError) || null)
    }
  })

  return (
    <Dialog
      title={timesheet ? `Week of ${formatDate(timesheet.weekStart)}` : 'New timesheet'}
      isOpen
      onOpenChange={(open) => !open && onClose()}
    >
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {timesheet?.status === 'Rejected' && timesheet.rejectionComment && (
          <Alert tone="warn">The client asked for a correction: “{timesheet.rejectionComment}”</Alert>
        )}
        {failure && <Alert>{failure}</Alert>}
        {timesheet ? (
          <p className="text-sm text-muted">
            {timesheet.staffName} at {timesheet.clientName}
          </p>
        ) : (
          <div className="grid grid-cols-2 gap-4">
            <FormSelect
              control={control}
              name="deploymentId"
              label="Deployment"
              isRequired
              options={deployments.map((d) => ({ value: d.id, label: `${d.staffName} at ${d.clientName}` }))}
            />
            <FormTextField control={control} name="weekStart" label="Week starting" type="date" isRequired description="A Monday" />
          </div>
        )}
        <fieldset>
          <legend className="mb-1.5 text-sm font-medium">Hours</legend>
          <div className="grid grid-cols-7 gap-2">
            {dayNames.map((day, i) => (
              <FormTextField key={day} control={control} name={`hours.${i}`} label={day} inputMode="decimal" />
            ))}
          </div>
          <p className="mt-2 text-sm" aria-live="polite">
            {total} hours this week
            {total > 50 && <span className="ml-2 font-medium text-warn">More than 50 hours: check before sending.</span>}
          </p>
        </fieldset>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={create.isPending || change.isPending}>
            Save draft
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

/** The API names a day's field hours[2]; the form names it hours.2. Returns a copy with the form's names. */
function withFormDayNames(error: unknown) {
  if (!(error instanceof ApiError) || !error.problem.errors) return error
  const errors = Object.fromEntries(
    Object.entries(error.problem.errors).map(([key, value]) => [key.replace(/^hours\[(\d)\]$/i, 'hours.$1'), value]),
  )
  return new ApiError({ ...error.problem, errors })
}
