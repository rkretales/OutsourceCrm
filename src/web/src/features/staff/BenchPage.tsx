import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { useCan } from '@/features/auth/permissions'
import { clientOptionsQuery } from '@/features/clients/api'
import { formatDate, isoDatePattern } from '@/lib/format'
import { benchQuery, currentRatesQuery, useDeployFromBench, type BenchEntry } from './api'

/** People with no current placement, longest-waiting first: the first to put forward for new requests. */
export function BenchPage() {
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(benchQuery(page))
  const canManage = useCan('staff.manage')
  // Placing needs the client's rates, which come from contracts.
  const canSeeRates = useCan('contracts.view')
  const canPlace = canManage && canSeeRates
  const [placing, setPlacing] = useState<BenchEntry | null>(null)

  const columns: Column<BenchEntry>[] = [
    {
      header: 'Name',
      cell: (b) => (
        <Link to="/staff/$staffId" params={{ staffId: b.staffMemberId }} className="font-medium text-ink hover:text-accent hover:underline">
          {b.fullName}
        </Link>
      ),
    },
    { header: 'On the bench', align: 'right', cell: (b) => `${b.daysOnBench} ${b.daysOnBench === 1 ? 'day' : 'days'}` },
    {
      header: 'Since',
      cell: (b) => (b.lastDeploymentEnded ? `Last placement ended ${formatDate(b.lastDeploymentEnded)}` : `Hired ${formatDate(b.hiredOn)}`),
    },
    ...(canPlace
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (b: BenchEntry) => (
              <Button size="sm" aria-label={`Place ${b.fullName}`} onPress={() => setPlacing(b)}>
                Place
              </Button>
            ),
          },
        ]
      : []),
  ]

  return (
    <>
      <PageHeader title="Bench" description="Staff with no current placement. Put them forward before hiring someone new." />
      <DataTable
        label="Bench"
        columns={columns}
        rows={data?.items}
        rowKey={(b) => b.staffMemberId}
        isLoading={isPending}
        empty="Everyone is placed."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {placing && <PlaceDialog person={placing} onClose={() => setPlacing(null)} />}
    </>
  )
}

const schema = z.object({
  clientId: z.string().min(1, 'Choose the client.'),
  rateLineId: z.string().min(1, 'Choose the role they fill.'),
  startDate: z.string().regex(isoDatePattern, 'Enter the first day with the client.'),
})

/** Places someone from the bench on one of a client's current rates. */
function PlaceDialog({ person, onClose }: { person: BenchEntry; onClose: () => void }) {
  const { data: clients = [] } = useQuery(clientOptionsQuery)
  const deploy = useDeployFromBench()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { clientId: '', rateLineId: '', startDate: '' },
  })
  const clientId = useWatch({ control, name: 'clientId' })
  const { data: rates = [] } = useQuery(currentRatesQuery(clientId))

  const submit = handleSubmit(async ({ rateLineId, startDate }) => {
    setFailure(null)
    try {
      await deploy.mutateAsync({ staffMemberId: person.staffMemberId, rateLineId, startDate })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['rateLineId', 'startDate'], setError) || null)
    }
  })

  return (
    <Dialog title={`Place ${person.fullName}`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormSelect
          control={control}
          name="clientId"
          label="Client"
          isRequired
          options={clients.filter((c) => c.status === 'Active').map((c) => ({ value: c.id, label: c.name }))}
        />
        <FormSelect
          control={control}
          name="rateLineId"
          label="Role"
          isRequired
          placeholder={clientId ? (rates.length ? 'Choose…' : 'No current rates') : 'Choose a client first'}
          options={rates.map((r) => ({
            value: r.rateLineId,
            label: r.contractReference ? `${r.roleTitle} (${r.contractReference})` : r.roleTitle,
          }))}
        />
        <FormTextField control={control} name="startDate" label="Start date" type="date" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={deploy.isPending}>
            Place
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
