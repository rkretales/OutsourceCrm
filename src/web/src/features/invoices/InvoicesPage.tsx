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
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { dateIn, formatDate, formatMoney, previousMonth } from '@/lib/format'
import { invoicesQuery, monthLabel, useRunInvoices, type InvoiceListItem } from './api'
import { InvoiceStatusBadge } from './InvoiceStatusBadge'

export function InvoicesPage() {
  const canManage = useCan('invoices.manage')
  const { company } = useMe()
  const [page, setPage] = useState(1)
  const { data, isPending } = useQuery(invoicesQuery(page))
  const [running, setRunning] = useState(false)
  const [outcome, setOutcome] = useState<string | null>(null)

  const columns: Column<InvoiceListItem>[] = [
    {
      header: 'Invoice',
      cell: (i) => (
        <Link to="/invoices/$invoiceId" params={{ invoiceId: i.id }} className="font-medium text-ink hover:text-accent hover:underline">
          {i.number ?? 'Draft'}
        </Link>
      ),
    },
    { header: 'Client', cell: (i) => i.clientName },
    { header: 'Month', cell: (i) => monthLabel(i.month) },
    { header: 'Status', cell: (i) => <InvoiceStatusBadge status={i.status} isOverdue={i.isOverdue} /> },
    { header: 'Due', cell: (i) => (i.dueOn ? formatDate(i.dueOn) : <span className="text-muted">—</span>) },
    { header: 'Total', align: 'right', cell: (i) => formatMoney(i.total, company.currency) },
  ]

  return (
    <>
      <PageHeader
        title="Invoices"
        description="One invoice per contract and month. A run builds drafts from deployments and approved hours; issuing makes them final."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setRunning(true)}>
              Run invoices
            </Button>
          )
        }
      />
      {outcome && (
        <div role="status" className="mb-4 rounded-md border border-ok/30 bg-ok-soft px-3 py-2 text-sm">
          {outcome}
        </div>
      )}
      <DataTable
        label="Invoices"
        columns={columns}
        rows={data?.items}
        rowKey={(i) => i.id}
        isLoading={isPending}
        empty="No invoices yet. Run a month to start."
      />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={setPage} />}
      {running && <RunDialog onClose={() => setRunning(false)} onDone={setOutcome} />}
    </>
  )
}

const schema = z.object({ month: z.string().regex(/^\d{4}-(0[1-9]|1[0-2])$/, 'Enter a month, such as 2026-10.') })

function RunDialog({ onClose, onDone }: { onClose: () => void; onDone: (message: string) => void }) {
  const run = useRunInvoices()
  const [failure, setFailure] = useState<string | null>(null)
  const { company } = useMe()
  // Last month in the company's calendar: on the morning of the 1st in Manila it is still the 31st in UTC.
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { month: previousMonth(dateIn(new Date(), company.timeZoneId)) },
  })

  const submit = handleSubmit(async ({ month }) => {
    setFailure(null)
    try {
      const result = await run.mutateAsync(month)
      const drafts = result.drafts.length
      onDone(
        `${monthLabel(month)}: ${drafts} ${drafts === 1 ? 'draft' : 'drafts'} ready` +
          (result.removed ? `, ${result.removed} empty removed.` : '.'),
      )
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['month'], setError) || null)
    }
  })

  return (
    <Dialog title="Run invoices" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          Builds or rebuilds a draft for every contract with something to bill. Issued invoices are left alone, and lines added by hand
          stay.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="month" label="Month" type="month" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={run.isPending}>
            Run
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
