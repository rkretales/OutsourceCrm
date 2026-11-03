import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { useMe } from '@/features/auth/session'
import { clientOptionsQuery, teamOptionsQuery } from '@/features/clients/api'
import { isoDatePattern } from '@/lib/format'
import { useOpenDeal } from './api'

const schema = z.object({
  clientId: z.string().min(1, 'Choose a client or prospect.'),
  title: z.string().trim().min(1, 'Give the deal a short title.').max(200),
  seats: z
    .string()
    .regex(/^\d+$/, 'Enter a number of seats from 1 to 10,000.')
    .refine((v) => Number(v) >= 1 && Number(v) <= 10_000, 'Enter a number of seats from 1 to 10,000.'),
  roleTitle: z.string().trim().min(1, 'Enter the role, such as Customer Support Agent.').max(100),
  monthlyRate: z
    .string()
    .regex(/^\d+(\.\d{1,2})?$/, 'Enter an amount, such as 1850 or 1850.50.')
    .refine((v) => Number(v) > 0, 'The rate must be more than zero.'),
  expectedCloseDate: z.string().regex(isoDatePattern, 'Enter the day you expect it to close.'),
  ownerId: z.string().min(1, 'Choose who owns the deal.'),
})

const fields = ['clientId', 'title', 'seats', 'roleTitle', 'monthlyRate', 'expectedCloseDate', 'ownerId'] as const

/**
 * Opens a deal. Its kind follows from the client: a prospect gets a new-client deal, an active client an
 * expansion. Renewal deals open themselves before a contract ends.
 */
export function DealDialog({ onClose }: { onClose: () => void }) {
  const { company } = useMe()
  const { data: clients = [] } = useQuery(clientOptionsQuery)
  const { data: people = [] } = useQuery(teamOptionsQuery)
  const open = useOpenDeal()
  const navigate = useNavigate()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { clientId: '', title: '', seats: '', roleTitle: '', monthlyRate: '', expectedCloseDate: '', ownerId: '' },
  })
  const clientId = useWatch({ control, name: 'clientId' })
  const client = clients.find((c) => c.id === clientId)
  const eligible = clients.filter((c) => c.status !== 'Former')

  const submit = handleSubmit(async ({ seats, monthlyRate, ...values }) => {
    if (!client) return
    setFailure(null)
    try {
      const { id } = await open.mutateAsync({
        ...values,
        clientId: client.id,
        kind: client.status === 'Prospect' ? 'NewClient' : 'Expansion',
        seats: Number(seats),
        monthlyRate: Number(monthlyRate),
      })
      onClose()
      await navigate({ to: '/deals/$dealId', params: { dealId: id } })
    } catch (error) {
      setFailure(applyServerErrors(error, [...fields], setError) || null)
    }
  })

  return (
    <Dialog title="New deal" isOpen onOpenChange={(isOpen) => !isOpen && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormSelect
          control={control}
          name="clientId"
          label="Client"
          isRequired
          options={eligible.map((c) => ({ value: c.id, label: c.name }))}
        />
        {client && (
          <p className="-mt-2 text-xs text-muted">
            {client.status === 'Prospect'
              ? 'A new-client deal: winning it makes the prospect a client.'
              : 'An expansion: more seats for an existing client.'}
          </p>
        )}
        <FormTextField control={control} name="title" label="Title" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="seats" label="Seats" inputMode="numeric" isRequired />
          <FormTextField control={control} name="roleTitle" label="Role" isRequired />
        </div>
        <div className="grid grid-cols-2 gap-4">
          <FormTextField
            control={control}
            name="monthlyRate"
            label="Monthly rate per seat"
            description={`In ${company.currency}`}
            inputMode="decimal"
            isRequired
          />
          <FormTextField control={control} name="expectedCloseDate" label="Expected close" type="date" isRequired />
        </div>
        <FormSelect
          control={control}
          name="ownerId"
          label="Owner"
          isRequired
          options={people.map((p) => ({ value: p.id, label: p.displayName }))}
        />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={open.isPending}>
            Create deal
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
