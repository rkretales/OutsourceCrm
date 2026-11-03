import { useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Form } from 'react-aria-components'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { CheckboxGroup } from '@/components/ui/CheckboxGroup'
import { Dialog } from '@/components/ui/Dialog'
import { TextField } from '@/components/ui/TextField'
import { rolesQuery, useInviteUser, type InvitedUser } from './api'

export function InviteUserDialog({ isOpen, onOpenChange }: { isOpen: boolean; onOpenChange: (open: boolean) => void }) {
  const { data: roles = [] } = useQuery(rolesQuery)
  const invite = useInviteUser()
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [roleIds, setRoleIds] = useState<string[]>([])
  const [invited, setInvited] = useState<InvitedUser | null>(null)

  function close(open: boolean) {
    if (open) return
    onOpenChange(false)
    setDisplayName('')
    setEmail('')
    setRoleIds([])
    setInvited(null)
    invite.reset()
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    invite.mutate({ displayName, email, roleIds }, { onSuccess: setInvited })
  }

  const internalRoles = roles.filter((r) => r.kind === 'Internal')
  const error = invite.error instanceof ApiError ? invite.error.message : invite.error ? 'The invitation could not be created.' : null

  return (
    <Dialog title="Invite user" isOpen={isOpen} onOpenChange={close}>
      {invited ? (
        <div className="flex flex-col gap-4">
          <p className="text-sm">
            Send this link to {invited.email}. It works once and expires on {new Date(invited.expiresAt).toLocaleDateString()}.
          </p>
          <TextField label="Invitation link" value={invited.invitationLink} isReadOnly />
          <div className="flex justify-end">
            <Button variant="primary" onPress={() => close(false)}>
              Done
            </Button>
          </div>
        </div>
      ) : (
        <Form onSubmit={submit} className="flex flex-col gap-4">
          {error && <Alert>{error}</Alert>}
          <TextField label="Name" isRequired value={displayName} onChange={setDisplayName} />
          <TextField label="Email" type="email" isRequired value={email} onChange={setEmail} />
          <CheckboxGroup
            label="Roles"
            value={roleIds}
            onChange={setRoleIds}
            options={internalRoles.map((r) => ({ value: r.id, label: r.name }))}
          />
          <div className="flex justify-end gap-2">
            <Button onPress={() => close(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isDisabled={invite.isPending}>
              Send invitation
            </Button>
          </div>
        </Form>
      )}
    </Dialog>
  )
}
