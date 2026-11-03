import { zodResolver } from '@hookform/resolvers/zod'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { CheckboxField } from '@/components/ui/CheckboxField'
import { Dialog } from '@/components/ui/Dialog'
import { isoDatePattern } from '@/lib/format'
import { useChangeContract, useCreateContract, type ContractDetail } from './api'

const wholeNumber = (min: number, max: number, message: string) =>
  z
    .string()
    .regex(/^\d+$/, message)
    .refine((v) => Number(v) >= min && Number(v) <= max, message)

const schema = z
  .object({
    reference: z.string().trim().max(100),
    startDate: z.string().regex(isoDatePattern, 'Enter the first day the contract covers.'),
    endDate: z.union([z.literal(''), z.string().regex(isoDatePattern, 'Enter a date, or leave it empty for an open-ended contract.')]),
    paymentTermsDays: wholeNumber(0, 365, 'Enter a number of days from 0 to 365.'),
    autoRenew: z.boolean(),
    renewalTermMonths: wholeNumber(1, 60, 'Enter a number of months from 1 to 60.'),
  })
  .refine((v) => !v.endDate || v.endDate >= v.startDate, {
    path: ['endDate'],
    message: 'The end date cannot be before the start date.',
  })

const fields = ['reference', 'startDate', 'endDate', 'paymentTermsDays', 'renewalTermMonths'] as const

/** Creates a contract for a client, or edits a contract's terms when `contract` is given. Rate lines are added on the contract page. */
export function ContractDialog({ clientId, contract, onClose }: { clientId?: string; contract?: ContractDetail; onClose: () => void }) {
  const create = useCreateContract()
  const change = useChangeContract(contract?.id ?? '')
  const navigate = useNavigate()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: {
      reference: contract?.reference ?? '',
      startDate: contract?.startDate ?? '',
      endDate: contract?.endDate ?? '',
      paymentTermsDays: String(contract?.paymentTermsDays ?? 30),
      autoRenew: contract?.autoRenew ?? false,
      renewalTermMonths: String(contract?.renewalTermMonths ?? 12),
    },
  })
  const { field: autoRenew } = useController({ control, name: 'autoRenew' })

  const submit = handleSubmit(async (values) => {
    setFailure(null)
    const terms = {
      reference: values.reference || null,
      startDate: values.startDate,
      endDate: values.endDate || null,
      paymentTermsDays: Number(values.paymentTermsDays),
      autoRenew: values.autoRenew,
      renewalTermMonths: Number(values.renewalTermMonths),
    }
    try {
      if (contract) {
        await change.mutateAsync(terms)
        onClose()
      } else {
        const { id } = await create.mutateAsync({
          ...terms,
          clientId: clientId!,
        })
        onClose()
        await navigate({
          to: '/contracts/$contractId',
          params: { contractId: id },
        })
      }
    } catch (error) {
      setFailure(applyServerErrors(error, [...fields], setError) || null)
    }
  })

  return (
    <Dialog title={contract ? 'Edit terms' : 'New contract'} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="reference" label="Reference" description="Your own reference, such as MSA-2026-014." />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="startDate" label="Start date" type="date" isRequired />
          <FormTextField control={control} name="endDate" label="End date" type="date" description="Leave empty if open-ended." />
        </div>
        <FormTextField control={control} name="paymentTermsDays" label="Payment terms (days)" inputMode="numeric" isRequired />
        <CheckboxField label="Renew automatically when it ends" isSelected={autoRenew.value} onChange={autoRenew.onChange} />
        <FormTextField control={control} name="renewalTermMonths" label="Renewal term (months)" inputMode="numeric" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={create.isPending || change.isPending}>
            {contract ? 'Save terms' : 'Create contract'}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
