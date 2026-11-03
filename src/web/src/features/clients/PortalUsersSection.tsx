import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/permissions'
import { InvitePersonDialog } from '@/features/users/InvitePersonDialog'
import { userStatusTone } from '@/features/users/status'
import { portalRolesQuery, portalUsersQuery, useInvitePortalUser } from './api'

/** People at the client who can sign in to the portal. */
export function PortalUsersSection({ clientId }: { clientId: string }) {
  const { data: users = [], isPending } = useQuery(portalUsersQuery(clientId))
  const canManage = useCan('clients.manage')
  const [inviting, setInviting] = useState(false)

  return (
    <section aria-labelledby="portal-heading" className="rounded-lg border border-line bg-surface p-5">
      <div className="mb-3 flex items-center justify-between">
        <h2 id="portal-heading" className="text-sm font-semibold">
          Portal access
        </h2>
        {canManage && (
          <Button size="sm" variant="quiet" onPress={() => setInviting(true)}>
            Invite to portal
          </Button>
        )}
      </div>
      {isPending ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : users.length === 0 ? (
        <p className="text-sm text-muted">Nobody at this client can sign in to the portal yet.</p>
      ) : (
        <ul aria-label="Portal users" className="flex flex-col gap-2 text-sm">
          {users.map((user) => (
            <li key={user.id} className="flex items-start justify-between gap-2">
              <span>
                <span className="block font-medium">{user.displayName}</span>
                <span className="block text-xs text-muted">{user.roles.join(', ') || 'No roles'}</span>
              </span>
              {user.status !== 'Active' && <Badge tone={userStatusTone[user.status]}>{user.status}</Badge>}
            </li>
          ))}
        </ul>
      )}
      {inviting && <InvitePortalUserDialog clientId={clientId} onClose={() => setInviting(false)} />}
    </section>
  )
}

function InvitePortalUserDialog({ clientId, onClose }: { clientId: string; onClose: () => void }) {
  const { data: roles = [] } = useQuery(portalRolesQuery)
  const invite = useInvitePortalUser(clientId)
  return (
    <InvitePersonDialog
      title="Invite to the client portal"
      roles={roles}
      invite={invite.mutateAsync}
      isPending={invite.isPending}
      onClose={onClose}
    />
  )
}
