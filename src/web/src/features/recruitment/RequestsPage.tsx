import { CompanyDate } from '@/components/CompanyDate'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { useCan } from '@/features/auth/permissions'
import { clientOptionsQuery } from '@/features/clients/api'
import { requestStatusLabel, requestStatusTone, requestsQuery, useRaiseRequest, type HeadcountRequest } from './api'

const columns: Column<HeadcountRequest>[] = [
  {
    header: 'Role',
    cell: (r) => (
      <Link
        to="/recruitment/requests/$requestId"
        params={{ requestId: r.id }}
        className="font-medium text-ink hover:text-accent hover:underline"
      >
        {r.roleTitle}
      </Link>
    ),
  },
  { header: 'Client', cell: (r) => r.clientName },
  { header: 'Filled', align: 'right', cell: (r) => `${r.hires} of ${r.positions}` },
  { header: 'Status', cell: (r) => <Badge tone={requestStatusTone[r.status]}>{requestStatusLabel[r.status]}</Badge> },
  { header: 'Raised', cell: (r) => <CompanyDate instant={r.createdAt} /> },
]

/** Open requests first: what recruitment is working to fill. */
export function RequestsPage({ page, onPageChange }: { page: number; onPageChange: (page: number) => void }) {
  const canManage = useCan('recruitment.manage')
  const { data, isPending } = useQuery(requestsQuery(page))
  const [raising, setRaising] = useState(false)

  return (
    <>
      <PageHeader
        title="Headcount requests"
        description="People clients have asked for. A request opens once the client's contract has a rate for the role."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setRaising(true)}>
              New request
            </Button>
          )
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
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={onPageChange} />}
      {raising && <NewRequestDialog onClose={() => setRaising(false)} />}
    </>
  )
}

const schema = z.object({
  clientId: z.string().min(1, 'Choose the client.'),
  roleTitle: z.string().trim().min(1, 'Enter the role, such as Support Agent.').max(100),
  positions: z
    .string()
    .regex(/^\d+$/, 'Enter a number of people.')
    .refine((v) => Number(v) >= 1 && Number(v) <= 1000, 'Ask for 1 to 1,000 people.'),
})

function NewRequestDialog({ onClose }: { onClose: () => void }) {
  const { data: clients = [] } = useQuery(clientOptionsQuery)
  const raise = useRaiseRequest()
  const navigate = useNavigate()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { clientId: '', roleTitle: '', positions: '' },
  })

  const submit = handleSubmit(async ({ positions, ...values }) => {
    setFailure(null)
    try {
      const { id } = await raise.mutateAsync({ ...values, positions: Number(positions) })
      onClose()
      await navigate({ to: '/recruitment/requests/$requestId', params: { requestId: id } })
    } catch (error) {
      setFailure(applyServerErrors(error, ['clientId', 'roleTitle', 'positions'], setError) || null)
    }
  })

  return (
    <Dialog title="New request" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormSelect
          control={control}
          name="clientId"
          label="Client"
          isRequired
          options={clients.filter((c) => c.status === 'Active').map((c) => ({ value: c.id, label: c.name }))}
        />
        <div className="grid grid-cols-[1fr_8rem] gap-4">
          <FormTextField control={control} name="roleTitle" label="Role" isRequired />
          <FormTextField control={control} name="positions" label="People" inputMode="numeric" isRequired />
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={raise.isPending}>
            Raise request
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
