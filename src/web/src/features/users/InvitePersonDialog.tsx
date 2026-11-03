import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormCheckboxGroup, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import type { InvitedUser } from './api'
import { InvitationLink } from './InvitationLink'

const schema = z.object({
  displayName: z.string().trim().min(1, 'Enter a name.').max(200),
  email: z.email('Enter an email address.'),
  roleIds: z.array(z.string()),
})

export type InvitePerson = z.infer<typeof schema>

interface InvitePersonDialogProps {
  title: string
  roles: { id: string; name: string }[]
  invite: (person: InvitePerson) => Promise<InvitedUser>
  isPending: boolean
  onClose: () => void
}

/** Name, email and roles in; a one-time link out. Used for internal users and for client portal users alike. */
export function InvitePersonDialog({ title, roles, invite, isPending, onClose }: InvitePersonDialogProps) {
  const [invited, setInvited] = useState<InvitedUser | null>(null)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { displayName: '', email: '', roleIds: [] as string[] },
  })

  const submit = handleSubmit(async (values) => {
    setFailure(null)
    try {
      setInvited(await invite(values))
    } catch (error) {
      setFailure(applyServerErrors(error, ['displayName', 'email', 'roleIds'], setError) || null)
    }
  })

  return (
    <Dialog title={title} isOpen onOpenChange={(open) => !open && onClose()}>
      {invited ? (
        <InvitationLink invitation={invited} onDone={onClose} />
      ) : (
        <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
          {failure && <Alert>{failure}</Alert>}
          <FormTextField control={control} name="displayName" label="Name" isRequired />
          <FormTextField control={control} name="email" label="Email" type="email" isRequired />
          <FormCheckboxGroup control={control} name="roleIds" label="Roles" options={roles.map((r) => ({ value: r.id, label: r.name }))} />
          <div className="flex justify-end gap-2">
            <Button onPress={onClose}>Cancel</Button>
            <Button type="submit" variant="primary" isDisabled={isPending}>
              Send invitation
            </Button>
          </div>
        </Form>
      )}
    </Dialog>
  )
}
