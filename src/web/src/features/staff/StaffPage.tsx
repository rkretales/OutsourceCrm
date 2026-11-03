import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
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
import { SearchField } from '@/components/ui/SearchField'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatMoney, isoDatePattern } from '@/lib/format'
import { useDebouncedValue } from '@/lib/useDebouncedValue'
import { costPattern, deploymentStatusTone, staffQuery, useAddStaffMember, type StaffMember } from './api'

export function StaffPage() {
  const canManage = useCan('staff.manage')
  const seesCost = useCan('rates.view')
  const { company } = useMe()
  const [text, setText] = useState('')
  const search = useDebouncedValue(text)
  // The page belongs to one search: a new search starts again at page 1.
  const [paging, setPaging] = useState({ search, page: 1 })
  const page = paging.search === search ? paging.page : 1
  const { data, isPending } = useQuery(staffQuery(page, search))
  const [adding, setAdding] = useState(false)

  const columns: Column<StaffMember>[] = [
    {
      header: 'Name',
      cell: (s) => (
        <Link to="/staff/$staffId" params={{ staffId: s.id }} className="font-medium text-ink hover:text-accent hover:underline">
          {s.fullName}
        </Link>
      ),
    },
    {
      header: 'Placement',
      cell: (s) =>
        s.placement ? (
          <span className="flex flex-wrap items-center gap-1.5">
            {s.placement.roleTitle ? `${s.placement.clientName} · ${s.placement.roleTitle}` : s.placement.clientName}
            {s.placement.status === 'Pending' && <Badge tone={deploymentStatusTone.Pending}>Starting</Badge>}
          </span>
        ) : (
          <Badge tone="warn">On the bench</Badge>
        ),
    },
    { header: 'Email', cell: (s) => <span className="text-muted">{s.email}</span> },
    ...(seesCost
      ? [
          {
            header: 'Monthly cost',
            align: 'right' as const,
            cell: (s: StaffMember) =>
              s.monthlyCost == null ? <span className="text-muted">—</span> : formatMoney(s.monthlyCost, company.currency),
          },
        ]
      : []),
  ]

  return (
    <>
      <PageHeader
        title="Staff"
        description="People the company employs to work for clients."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setAdding(true)}>
              New staff member
            </Button>
          )
        }
      />
      <div className="mb-3">
        <SearchField label="Search staff" value={text} onChange={setText} />
      </div>
      <DataTable label="Staff" columns={columns} rows={data?.items} rowKey={(s) => s.id} isLoading={isPending} empty="No staff found." />
      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={(next) => setPaging({ search, page: next })} />
      )}
      {adding && <StaffDialog onClose={() => setAdding(false)} />}
    </>
  )
}

const schema = z.object({
  fullName: z.string().trim().min(1, 'Enter the person’s name.').max(200),
  email: z.email('Enter an email address.'),
  phone: z.string().max(50),
  hiredOn: z.string().regex(isoDatePattern, 'Enter the hire date.'),
  monthlyCost: z.union([z.literal(''), z.string().regex(costPattern, 'Enter an amount, such as 950 or 950.50.')]),
})

/** Adds someone hired outside recruitment. The cost field appears only for people who can see rates. */
function StaffDialog({ onClose }: { onClose: () => void }) {
  const seesCost = useCan('rates.view')
  const { company } = useMe()
  const add = useAddStaffMember()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { fullName: '', email: '', phone: '', hiredOn: '', monthlyCost: '' },
  })

  const submit = handleSubmit(async ({ phone, monthlyCost, ...values }) => {
    setFailure(null)
    try {
      await add.mutateAsync({ ...values, phone: phone || null, monthlyCost: monthlyCost ? Number(monthlyCost) : null })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['fullName', 'email', 'phone', 'hiredOn', 'monthlyCost'], setError) || null)
    }
  })

  return (
    <Dialog title="New staff member" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          For someone hired outside recruitment. People hired from a headcount request are added for you.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="fullName" label="Full name" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="email" label="Email" type="email" isRequired />
          <FormTextField control={control} name="phone" label="Phone" type="tel" />
        </div>
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="hiredOn" label="Hired on" type="date" isRequired />
          {seesCost && (
            <FormTextField
              control={control}
              name="monthlyCost"
              label="Monthly cost"
              description={`In ${company.currency}`}
              inputMode="decimal"
            />
          )}
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={add.isPending}>
            Add staff member
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
