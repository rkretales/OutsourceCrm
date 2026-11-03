import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge, type BadgeTone } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Table, Td, Th } from '@/components/ui/Table'
import { useMe } from '@/features/auth/session'
import { useChangeUser, usersQuery, type User } from './api'
import { InviteUserDialog } from './InviteUserDialog'

const statusTone: Record<User['status'], BadgeTone> = { Active: 'ok', Invited: 'accent', Deactivated: 'neutral' }

export function UsersPage() {
  const me = useMe()
  const { data: users = [], isPending } = useQuery(usersQuery)
  const changeUser = useChangeUser()
  const [inviting, setInviting] = useState(false)
  const [deactivating, setDeactivating] = useState<User | null>(null)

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
                <Badge tone={statusTone[user.status]}>{user.status}</Badge>
              </Td>
              <Td className="text-right">
                {user.id !== me.id &&
                  (user.status === 'Deactivated' ? (
                    <Button variant="quiet" aria-label={`Reactivate ${user.displayName}`} onPress={() => changeUser.mutate({ id: user.id, isActive: true })}>
                      Reactivate
                    </Button>
                  ) : (
                    <Button variant="quiet" aria-label={`Deactivate ${user.displayName}`} onPress={() => setDeactivating(user)}>
                      Deactivate
                    </Button>
                  ))}
              </Td>
            </tr>
          ))}
        </tbody>
      </Table>

      <InviteUserDialog isOpen={inviting} onOpenChange={setInviting} />
      <ConfirmDialog
        title="Deactivate user"
        isOpen={deactivating !== null}
        onOpenChange={(open) => !open && setDeactivating(null)}
        confirmLabel="Deactivate"
        isPending={changeUser.isPending}
        onConfirm={() =>
          deactivating && changeUser.mutate({ id: deactivating.id, isActive: false }, { onSuccess: () => setDeactivating(null) })
        }
      >
        {deactivating?.displayName} will be signed out at once and cannot sign in until reactivated.
      </ConfirmDialog>
    </>
  )
}
