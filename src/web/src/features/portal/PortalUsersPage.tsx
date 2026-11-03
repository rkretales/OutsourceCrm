import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { InvitePersonDialog } from '@/features/users/InvitePersonDialog'
import { userStatusTone } from '@/features/users/status'
import { portalRolesQuery, portalUsersQuery, useInvitePortalColleague, type PortalUser } from './api'

const columns: Column<PortalUser>[] = [
  { header: 'Name', cell: (u) => <span className="font-medium">{u.displayName}</span> },
  { header: 'Email', cell: (u) => <span className="text-muted">{u.email}</span> },
  { header: 'Roles', cell: (u) => u.roles.join(', ') },
  { header: 'Status', cell: (u) => <Badge tone={userStatusTone[u.status]}>{u.status}</Badge> },
]

/** A Client Admin's list of the people at their business who can sign in to the portal. */
export function PortalUsersPage() {
  const { data: users, isPending } = useQuery(portalUsersQuery)
  const { data: roles = [] } = useQuery(portalRolesQuery)
  const invite = useInvitePortalColleague()
  const [inviting, setInviting] = useState(false)

  return (
    <>
      <PageHeader
        title="Portal users"
        description="People at your business who can sign in to this portal."
        actions={
          <Button variant="primary" onPress={() => setInviting(true)}>
            Invite a colleague
          </Button>
        }
      />
      <DataTable label="Portal users" columns={columns} rows={users} rowKey={(u) => u.id} isLoading={isPending} empty="Nobody else yet." />
      {inviting && (
        <InvitePersonDialog
          title="Invite a colleague"
          roles={roles}
          invite={invite.mutateAsync}
          isPending={invite.isPending}
          onClose={() => setInviting(false)}
        />
      )}
    </>
  )
}
