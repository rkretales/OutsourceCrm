import { zodResolver } from '@hookform/resolvers/zod'
import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { isoDatePattern } from '@/lib/format'
import { invoiceQuery, useAddLine, useInvoiceAction, useRemoveLine, type InvoiceLine } from './api'
import { InvoiceView } from './InvoiceView'

export function InvoicePage({ invoiceId }: { invoiceId: string }) {
  const { data: invoice } = useSuspenseQuery(invoiceQuery(invoiceId))
  const { company } = useMe()
  const canManage = useCan('invoices.manage')
  const canIssue = useCan('invoices.issue')
  const action = useInvoiceAction(invoiceId)
  const remove = useRemoveLine(invoiceId)
  const [adding, setAdding] = useState(false)
  const [confirming, setConfirming] = useState<'issue' | 'void' | null>(null)
  const [paying, setPaying] = useState(false)
  const isDraft = invoice.status === 'Draft'

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/invoices" className="hover:text-ink hover:underline">
          Invoices
        </Link>
      </nav>
      {action.error && <Alert>{action.error.message}</Alert>}
      {remove.error && <Alert>{remove.error.message}</Alert>}
      <div className="mb-2 flex flex-wrap justify-end gap-2">
        {isDraft && canManage && <Button onPress={() => setAdding(true)}>Add line</Button>}
        {isDraft && canIssue && (
          <Button variant="primary" onPress={() => setConfirming('issue')}>
            Issue
          </Button>
        )}
        {invoice.status === 'Issued' && canIssue && (
          <>
            <Button onPress={() => setConfirming('void')}>Void</Button>
            <Button variant="primary" onPress={() => setPaying(true)}>
              Record payment
            </Button>
          </>
        )}
      </div>
      <InvoiceView
        invoice={invoice}
        currency={company.currency}
        onRemoveLine={isDraft && canManage ? (line: InvoiceLine) => remove.mutate(line.id) : undefined}
      />

      {adding && <AddLineDialog invoiceId={invoiceId} currency={company.currency} onClose={() => setAdding(false)} />}
      {paying && <PaymentDialog invoiceId={invoiceId} onClose={() => setPaying(false)} />}
      <ConfirmDialog
        title={confirming === 'void' ? 'Void invoice' : 'Issue invoice'}
        isOpen={confirming !== null}
        onOpenChange={(open) => !open && setConfirming(null)}
        confirmLabel={confirming === 'void' ? 'Void' : 'Issue'}
        confirmVariant={confirming === 'void' ? 'danger' : 'primary'}
        isPending={action.isPending}
        onConfirm={() => confirming && action.mutate({ kind: confirming }, { onSettled: () => setConfirming(null) })}
      >
        {confirming === 'void'
          ? 'The invoice is cancelled and its number is never reused. Its hours and seats are billed again on the next run.'
          : 'The invoice gets the next number and can no longer change. Its due date follows the contract’s payment terms.'}
      </ConfirmDialog>
    </>
  )
}

const lineSchema = z.object({
  description: z.string().trim().min(1, 'Describe the charge.').max(300),
  quantity: z
    .string()
    .regex(/^-?\d+(\.\d{1,2})?$/, 'Enter a number.')
    .refine((v) => Number(v) !== 0, 'The quantity cannot be zero.'),
  unitPrice: z.string().regex(/^-?\d+(\.\d{1,2})?$/, 'Enter an amount, such as 85 or 85.50.'),
})

/** A charge added by hand: equipment, a one-off fee, or a credit (a negative amount). It stays when the draft is rebuilt. */
function AddLineDialog({ invoiceId, currency, onClose }: { invoiceId: string; currency: string; onClose: () => void }) {
  const add = useAddLine(invoiceId)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(lineSchema),
    defaultValues: { description: '', quantity: '1', unitPrice: '' },
  })

  const submit = handleSubmit(async ({ description, quantity, unitPrice }) => {
    setFailure(null)
    try {
      await add.mutateAsync({ description, quantity: Number(quantity), unitPrice: Number(unitPrice) })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['description', 'quantity', 'unitPrice'], setError) || null)
    }
  })

  return (
    <Dialog title="Add line" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">For charges outside deployments and hours. Use a negative price for a credit.</p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="description" label="Description" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="quantity" label="Quantity" inputMode="decimal" isRequired />
          <FormTextField
            control={control}
            name="unitPrice"
            label="Unit price"
            description={`In ${currency}`}
            inputMode="decimal"
            isRequired
          />
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={add.isPending}>
            Add line
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

const paymentSchema = z.object({ paidOn: z.string().regex(isoDatePattern, 'Enter the day the payment arrived.') })

function PaymentDialog({ invoiceId, onClose }: { invoiceId: string; onClose: () => void }) {
  const pay = useInvoiceAction(invoiceId)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(paymentSchema), defaultValues: { paidOn: '' } })

  const submit = handleSubmit(async ({ paidOn }) => {
    setFailure(null)
    try {
      await pay.mutateAsync({ kind: 'payment', paidOn })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['paidOn'], setError) || null)
    }
  })

  return (
    <Dialog title="Record payment" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="paidOn" label="Paid on" type="date" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={pay.isPending}>
            Record payment
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
