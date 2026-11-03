import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormRadioGroup, FormSelect, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { teamOptionsQuery, useChangeClient, useCreateClient, type ClientDetail } from './api'

const schema = z.object({
  name: z.string().trim().min(1, 'Enter the client’s name.').max(200),
  status: z.enum(['Prospect', 'Active', 'Former']),
  accountManagerId: z.string().min(1, 'Choose an account manager.'),
  industry: z.string().max(100),
  country: z.string().regex(/^([A-Za-z]{2})?$/, 'Use a two-letter country code, such as AU.'),
})

const statusOptions = [
  { value: 'Prospect', label: 'Prospect', description: 'Not yet buying; becomes a client when a deal is won.' },
  { value: 'Active', label: 'Active client' },
  { value: 'Former', label: 'Former client', description: 'No longer buys staff; kept for history.' },
]

/** Creates a client, or edits one when `client` is given. A new client opens its page once saved. */
export function ClientDialog({ client, onClose }: { client?: ClientDetail; onClose: () => void }) {
  const { data: people = [] } = useQuery(teamOptionsQuery)
  const create = useCreateClient()
  const change = useChangeClient(client?.id ?? '')
  const navigate = useNavigate()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: {
      name: client?.name ?? '',
      status: client?.status ?? 'Prospect',
      accountManagerId: client?.accountManager.id ?? '',
      industry: client?.industry ?? '',
      country: client?.country ?? '',
    },
  })

  const submit = handleSubmit(async ({ industry, country, ...values }) => {
    setFailure(null)
    const details = { ...values, industry: industry || null, country: country || null }
    try {
      if (client) {
        await change.mutateAsync(details)
        onClose()
      } else {
        const { id } = await create.mutateAsync(details)
        onClose()
        await navigate({ to: '/clients/$clientId', params: { clientId: id } })
      }
    } catch (error) {
      setFailure(applyServerErrors(error, ['name', 'status', 'accountManagerId', 'industry', 'country'], setError) || null)
    }
  })

  return (
    <Dialog title={client ? `Edit ${client.name}` : 'New client'} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="name" label="Name" isRequired />
        <FormRadioGroup control={control} name="status" label="Status" options={client ? statusOptions : statusOptions.slice(0, 2)} />
        <FormSelect
          control={control}
          name="accountManagerId"
          label="Account manager"
          isRequired
          options={people.map((p) => ({ value: p.id, label: p.displayName }))}
        />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="industry" label="Industry" />
          <FormTextField control={control} name="country" label="Country" description="Two-letter code" maxLength={2} />
        </div>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={create.isPending || change.isPending}>
            {client ? 'Save client' : 'Create client'}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
