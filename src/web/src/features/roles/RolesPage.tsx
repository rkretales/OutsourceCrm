import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/Dialog'
import { PageHeader } from '@/components/ui/PageHeader'
import { Table, Td, Th } from '@/components/ui/Table'
import { rolesQuery, type Role } from '@/features/users/api'
import { useDeleteRole } from './api'
import { RoleDialog } from './RoleDialog'

export function RolesPage() {
  const { data: roles = [] } = useQuery(rolesQuery)
  const remove = useDeleteRole()
  const [editing, setEditing] = useState<Role | 'new' | null>(null)
  const [deleting, setDeleting] = useState<Role | null>(null)

  return (
    <>
      <PageHeader
        title="Roles"
        description="A role is a set of permissions. Users can hold several roles and get everything those roles allow."
        actions={
          <Button variant="primary" onPress={() => setEditing('new')}>
            New role
          </Button>
        }
      />
      {remove.error instanceof ApiError && <Alert>{remove.error.message}</Alert>}
      <Table label="Roles">
        <thead>
          <tr>
            <Th>Role</Th>
            <Th>Used by</Th>
            <Th>Clients</Th>
            <Th className="text-right">Permissions</Th>
            <Th className="text-right">Users</Th>
            <Th>
              <span className="sr-only">Actions</span>
            </Th>
          </tr>
        </thead>
        <tbody>
          {roles.map((role) => (
            <tr key={role.id}>
              <Td className="font-medium">
                {role.name} {role.isLocked && <Badge>Locked</Badge>}
              </Td>
              <Td>{role.kind === 'Internal' ? 'Internal users' : 'Client portal'}</Td>
              <Td>{role.kind === 'Portal' ? 'Own client' : role.dataScope === 'All' ? 'All clients' : 'Assigned clients'}</Td>
              <Td className="text-right tabular-nums">{role.permissions.length}</Td>
              <Td className="text-right tabular-nums">{role.userCount}</Td>
              <Td className="text-right whitespace-nowrap">
                {!role.isLocked && (
                  <>
                    <Button variant="quiet" aria-label={`Edit ${role.name}`} onPress={() => setEditing(role)}>
                      Edit
                    </Button>
                    <Button variant="quiet" aria-label={`Delete ${role.name}`} onPress={() => setDeleting(role)}>
                      Delete
                    </Button>
                  </>
                )}
              </Td>
            </tr>
          ))}
        </tbody>
      </Table>

      {editing && (
        <RoleDialog
          key={editing === 'new' ? 'new' : editing.id}
          role={editing === 'new' ? undefined : editing}
          isOpen
          onClose={() => setEditing(null)}
        />
      )}
      <ConfirmDialog
        title="Delete role"
        isOpen={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        confirmLabel="Delete"
        isPending={remove.isPending}
        onConfirm={() => deleting && remove.mutate(deleting.id, { onSettled: () => setDeleting(null) })}
      >
        Delete the {deleting?.name} role? This cannot be undone.
      </ConfirmDialog>
    </>
  )
}
