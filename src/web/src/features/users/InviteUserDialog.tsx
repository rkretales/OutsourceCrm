import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormCheckboxGroup, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { rolesQuery, useInviteUser, type InvitedUser } from './api'
import { InvitationLink } from './InvitationLink'

const schema = z.object({
  displayName: z.string().trim().min(1, 'Enter a name.').max(200),
  email: z.email('Enter an email address.'),
  roleIds: z.array(z.string()),
})

export function InviteUserDialog({ isOpen, onOpenChange }: { isOpen: boolean; onOpenChange: (open: boolean) => void }) {
  const { data: roles = [] } = useQuery(rolesQuery)
  const invite = useInviteUser()
  const [invited, setInvited] = useState<InvitedUser | null>(null)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError, reset } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { displayName: '', email: '', roleIds: [] as string[] },
  })

  function close() {
    onOpenChange(false)
    reset()
    setInvited(null)
    setFailure(null)
  }

  const submit = handleSubmit(async (values) => {
    setFailure(null)
    try {
      setInvited(await invite.mutateAsync(values))
    } catch (error) {
      setFailure(applyServerErrors(error, ['displayName', 'email', 'roleIds'], setError) || null)
    }
  })

  return (
    <Dialog title="Invite user" isOpen={isOpen} onOpenChange={(open) => !open && close()}>
      {invited ? (
        <InvitationLink invitation={invited} onDone={close} />
      ) : (
        <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
          {failure && <Alert>{failure}</Alert>}
          <FormTextField control={control} name="displayName" label="Name" isRequired />
          <FormTextField control={control} name="email" label="Email" type="email" isRequired />
          <FormCheckboxGroup
            control={control}
            name="roleIds"
            label="Roles"
            options={roles.filter((r) => r.kind === 'Internal').map((r) => ({ value: r.id, label: r.name }))}
          />
          <div className="flex justify-end gap-2">
            <Button onPress={close}>Cancel</Button>
            <Button type="submit" variant="primary" isDisabled={invite.isPending}>
              Send invitation
            </Button>
          </div>
        </Form>
      )}
    </Dialog>
  )
}
