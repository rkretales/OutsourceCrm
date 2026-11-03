import { CompanyDate } from '@/components/CompanyDate'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { requestStatusLabel, requestStatusTone, type HeadcountRequest } from '@/features/recruitment/api'
import { portalRequestsQuery, useAskForStaff } from './recruitmentApi'

const columns: Column<HeadcountRequest>[] = [
  { header: 'Role', cell: (r) => <span className="font-medium">{r.roleTitle}</span> },
  { header: 'Filled', align: 'right', cell: (r) => `${r.hires} of ${r.positions}` },
  { header: 'Status', cell: (r) => <Badge tone={requestStatusTone[r.status]}>{requestStatusLabel[r.status]}</Badge> },
  { header: 'Asked', cell: (r) => <CompanyDate instant={r.createdAt} /> },
]

/** A client's requests for staff, and asking for more. */
export function PortalHeadcountPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(portalRequestsQuery(page))
  const [asking, setAsking] = useState(false)

  return (
    <>
      <PageHeader
        title="Headcount requests"
        description="People you have asked for, and how many have been placed."
        actions={
          <Button variant="primary" onPress={() => setAsking(true)}>
            Ask for staff
          </Button>
        }
      />
      <DataTable
        label="Headcount requests"
        columns={columns}
        rows={data?.items}
        rowKey={(r) => r.id}
        isLoading={isPending}
        empty="No requests yet."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {asking && <AskForStaffDialog onClose={() => setAsking(false)} />}
    </>
  )
}

const schema = z.object({
  roleTitle: z.string().trim().min(1, 'Enter the role you need, such as Support Agent.').max(100),
  positions: z
    .string()
    .regex(/^\d+$/, 'Enter a number of people.')
    .refine((v) => Number(v) >= 1 && Number(v) <= 1000, 'Ask for 1 to 1,000 people.'),
})

function AskForStaffDialog({ onClose }: { onClose: () => void }) {
  const ask = useAskForStaff()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(schema), defaultValues: { roleTitle: '', positions: '' } })

  const submit = handleSubmit(async ({ roleTitle, positions }) => {
    setFailure(null)
    try {
      await ask.mutateAsync({ roleTitle, positions: Number(positions) })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['roleTitle', 'positions'], setError) || null)
    }
  })

  return (
    <Dialog title="Ask for staff" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">Your account team starts looking straight away and will submit candidates for you to approve.</p>
        {failure && <Alert>{failure}</Alert>}
        <div className="grid grid-cols-[1fr_9rem] gap-4">
          <FormTextField control={control} name="roleTitle" label="Role" isRequired />
          <FormTextField control={control} name="positions" label="How many people" inputMode="numeric" isRequired />
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={ask.isPending}>
            Send request
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
