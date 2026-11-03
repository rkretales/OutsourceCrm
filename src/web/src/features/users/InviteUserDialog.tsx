import { useQuery } from '@tanstack/react-query'
import { rolesQuery, useInviteUser } from './api'
import { InvitePersonDialog } from './InvitePersonDialog'

export function InviteUserDialog({ onClose }: { onClose: () => void }) {
  const { data: roles = [] } = useQuery(rolesQuery)
  const invite = useInviteUser()

  return (
    <InvitePersonDialog
      title="Invite user"
      roles={roles.filter((r) => r.kind === 'Internal')}
      invite={invite.mutateAsync}
      isPending={invite.isPending}
      onClose={onClose}
    />
  )
}
