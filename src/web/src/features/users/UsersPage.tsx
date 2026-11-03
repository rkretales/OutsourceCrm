import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Table, Td, Th } from '@/components/ui/Table'
import { useMe } from '@/features/auth/session'
import { useChangeUser, useReissueInvitation, usersQuery, type InvitedUser, type User } from './api'
import { InvitationLink } from './InvitationLink'
import { InviteUserDialog } from './InviteUserDialog'
import { userStatusTone } from './status'
import { UserRolesDialog } from './UserRolesDialog'

export function UsersPage() {
  const me = useMe()
  const { data: users = [], isPending } = useQuery(usersQuery)
  const changeUser = useChangeUser()
  const reissue = useReissueInvitation()
  const [inviting, setInviting] = useState(false)
  const [editingRoles, setEditingRoles] = useState<User | null>(null)
  const [deactivating, setDeactivating] = useState<User | null>(null)
  const [reissued, setReissued] = useState<InvitedUser | null>(null)
  const failure = [changeUser.error, reissue.error].find((e) => e instanceof ApiError)

  return (
    <>
      <PageHeader
        title="Users"
        description="People who can sign in to run the company. Client portal users are managed on each client."
        actions={
          <Button variant="primary" onPress={() => setInviting(true)}>
            Invite user
          </Button>
        }
      />
      {failure && (
        <div className="mb-4">
          <Alert>{failure.message}</Alert>
        </div>
      )}
      <Table label="Users">
        <thead>
          <tr>
            <Th>Name</Th>
            <Th>Email</Th>
            <Th>Roles</Th>
            <Th>Status</Th>
            <Th>
              <span className="sr-only">Actions</span>
            </Th>
          </tr>
        </thead>
        <tbody>
          {isPending && (
            <tr>
              <Td colSpan={5} className="text-muted">
                Loading users…
              </Td>
            </tr>
          )}
          {users.map((user) => (
            <tr key={user.id}>
              <Td className="font-medium">{user.displayName}</Td>
              <Td className="text-muted">{user.email}</Td>
              <Td>
                <span className="flex flex-wrap gap-1">
                  {user.roles.map((role) => (
                    <Badge key={role.id}>{role.name}</Badge>
                  ))}
                </span>
              </Td>
              <Td>
                <Badge tone={userStatusTone[user.status]}>{user.status}</Badge>
              </Td>
              <Td className="text-right whitespace-nowrap">
                {user.id !== me.id && (
                  <span className="inline-flex gap-1">
                    <Button
                      size="sm"
                      variant="quiet"
                      aria-label={`Change roles for ${user.displayName}`}
                      onPress={() => setEditingRoles(user)}
                    >
                      Roles
                    </Button>
                    {user.status === 'Invited' && (
                      <Button
                        size="sm"
                        variant="quiet"
                        aria-label={`New invitation link for ${user.displayName}`}
                        onPress={() => reissue.mutate(user.id, { onSuccess: setReissued })}
                      >
                        New link
                      </Button>
                    )}
                    {user.status === 'Deactivated' ? (
                      <Button
                        size="sm"
                        variant="quiet"
                        aria-label={`Reactivate ${user.displayName}`}
                        onPress={() => changeUser.mutate({ id: user.id, isActive: true })}
                      >
                        Reactivate
                      </Button>
                    ) : (
                      <Button size="sm" variant="quiet" aria-label={`Deactivate ${user.displayName}`} onPress={() => setDeactivating(user)}>
                        Deactivate
                      </Button>
                    )}
                  </span>
                )}
              </Td>
            </tr>
          ))}
        </tbody>
      </Table>

      {inviting && <InviteUserDialog onClose={() => setInviting(false)} />}
      {editingRoles && <UserRolesDialog key={editingRoles.id} user={editingRoles} onClose={() => setEditingRoles(null)} />}
      <Dialog title="Invitation link" isOpen={reissued !== null} onOpenChange={(open) => !open && setReissued(null)}>
        {reissued && <InvitationLink invitation={reissued} onDone={() => setReissued(null)} />}
      </Dialog>
      <ConfirmDialog
        title="Deactivate user"
        isOpen={deactivating !== null}
        onOpenChange={(open) => !open && setDeactivating(null)}
        confirmLabel="Deactivate"
        isPending={changeUser.isPending}
        onConfirm={() =>
          deactivating && changeUser.mutate({ id: deactivating.id, isActive: false }, { onSettled: () => setDeactivating(null) })
        }
      >
        {deactivating?.displayName} will be signed out at once and cannot sign in until reactivated.
      </ConfirmDialog>
    </>
  )
}
