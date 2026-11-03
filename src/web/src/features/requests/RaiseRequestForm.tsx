import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormSelect, FormTextAreaField, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { categoryLabel, type RequestCategory, type RequestPriority } from './api'

export interface RaisedRequest {
  clientId: string
  title: string
  category: RequestCategory
  priority: RequestPriority
  body: string
}

const priorities = [
  { value: 'P1', label: 'P1: business stopped' },
  { value: 'P2', label: 'P2: badly affected' },
  { value: 'P3', label: 'P3: affected, can wait a little' },
  { value: 'P4', label: 'P4: a question or small change' },
]

const schema = z.object({
  clientId: z.string(),
  title: z.string().trim().min(1, 'Give the request a subject.').max(200),
  category: z.string().min(1),
  priority: z.string().min(1),
  body: z.string().trim().min(1, 'Describe what you need.').max(4000),
})

/**
 * Raises a request. The company side chooses the client (<paramref name="clients"/>); the portal raises for its own
 * client and passes none.
 */
export function RaiseRequestDialog({
  clients,
  onRaise,
  onClose,
}: {
  clients?: { value: string; label: string }[]
  onRaise: (request: RaisedRequest) => Promise<void>
  onClose: () => void
}) {
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(clients ? schema.extend({ clientId: z.string().min(1, 'Choose the client.') }) : schema),
    defaultValues: { clientId: '', title: '', category: 'General', priority: 'P3', body: '' },
  })

  const submit = handleSubmit(async (values) => {
    setFailure(null)
    try {
      await onRaise({ ...values, category: values.category as RequestCategory, priority: values.priority as RequestPriority })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['clientId', 'title', 'category', 'priority', 'body'], setError) || null)
    }
  })

  return (
    <Dialog title="New request" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        {clients && <FormSelect control={control} name="clientId" label="Client" isRequired options={clients} />}
        <FormTextField control={control} name="title" label="Subject" isRequired />
        <div className="grid grid-cols-2 gap-4">
          <FormSelect
            control={control}
            name="category"
            label="Category"
            options={Object.entries(categoryLabel).map(([value, label]) => ({ value, label }))}
          />
          <FormSelect control={control} name="priority" label="Priority" options={priorities} />
        </div>
        <FormTextAreaField control={control} name="body" label="Details" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary">
            Send request
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
