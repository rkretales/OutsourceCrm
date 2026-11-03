import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { isoDatePattern } from '@/lib/format'
import { useMe } from '@/features/auth/session'
import { billingModelLabel, useAddRateLine, useEndRateLine, type BillingModel, type RateLine } from './api'


const addSchema = z
  .object({
    roleTitle: z.string().trim().min(1, 'Enter the role, such as Senior Developer.').max(100),
    billingModel: z.enum(['PerSeatMonthly', 'Hourly']),
    rate: z
      .string()
      .regex(/^\d+(\.\d{1,2})?$/, 'Enter an amount, such as 4200 or 18.50.')
      .refine((v) => Number(v) > 0, 'The rate must be more than zero.'),
    effectiveFrom: z.string().regex(isoDatePattern, 'Enter the first day this rate applies.'),
    effectiveTo: z.union([z.literal(''), z.string().regex(isoDatePattern, 'Enter a date, or leave it empty.')]),
  })
  .refine((v) => !v.effectiveTo || v.effectiveTo >= v.effectiveFrom, {
    path: ['effectiveTo'],
    message: 'The last day cannot be before the first day.',
  })

/** Adds a role's rate to the contract's rate card. */
export function AddRateDialog({ contractId, onClose }: { contractId: string; onClose: () => void }) {
  const { company } = useMe()
  const add = useAddRateLine(contractId)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(addSchema),
    defaultValues: {
      roleTitle: '',
      billingModel: 'PerSeatMonthly' as BillingModel,
      rate: '',
      effectiveFrom: '',
      effectiveTo: '',
    },
  })

  const submit = handleSubmit(async ({ rate, effectiveTo, ...values }) => {
    setFailure(null)
    try {
      await add.mutateAsync({
        ...values,
        rate: Number(rate),
        effectiveTo: effectiveTo || null,
      })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['roleTitle', 'billingModel', 'rate', 'effectiveFrom', 'effectiveTo'], setError) || null)
    }
  })

  return (
    <Dialog title="Add rate" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="roleTitle" label="Role" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormSelect
            control={control}
            name="billingModel"
            label="Billing"
            options={Object.entries(billingModelLabel).map(([value, label]) => ({ value, label }))}
          />
          <FormTextField control={control} name="rate" label="Rate" description={`In ${company.currency}`} inputMode="decimal" isRequired />
        </div>
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="effectiveFrom" label="From" type="date" isRequired />
          <FormTextField control={control} name="effectiveTo" label="To" type="date" description="Leave empty to run with the contract." />
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={add.isPending}>
            Add rate
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

const endSchema = z.object({
  effectiveTo: z.string().regex(isoDatePattern, 'Enter the last day this rate applies.'),
})

/** Sets a rate's last day, usually the day before the role's new rate starts. */
export function EndRateDialog({ contractId, line, onClose }: { contractId: string; line: RateLine; onClose: () => void }) {
  const end = useEndRateLine(contractId)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(endSchema),
    defaultValues: { effectiveTo: line.effectiveTo ?? '' },
  })

  const submit = handleSubmit(async ({ effectiveTo }) => {
    setFailure(null)
    try {
      await end.mutateAsync({ id: line.id, effectiveTo })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['effectiveTo'], setError) || null)
    }
  })

  return (
    <Dialog title="End rate" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">
          {line.roleTitle} stops being billed at this rate after the day you choose. Add the new rate from the next day.
        </p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="effectiveTo" label="Last day" type="date" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={end.isPending}>
            End rate
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
