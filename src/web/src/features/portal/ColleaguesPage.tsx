import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { InvitePersonDialog } from '@/features/users/InvitePersonDialog'

type Colleague = components['schemas']['PortalUser']

const colleaguesQuery = queryOptions({
  queryKey: ['portal', 'users'],
  queryFn: async () => (await api.GET('/api/portal/users')).data ?? [],
})

const rolesQuery = queryOptions({
  queryKey: ['portal', 'roles'],
  queryFn: async () => (await api.GET('/api/portal/roles')).data ?? [],
})

const columns: Column<Colleague>[] = [
  { header: 'Name', cell: (c) => <span className="font-medium">{c.displayName}</span> },
  { header: 'Email', cell: (c) => <span className="text-muted">{c.email}</span> },
  { header: 'Roles', cell: (c) => c.roles.join(', ') },
  { header: 'Status', cell: (c) => <Badge tone={c.status === 'Active' ? 'ok' : c.status === 'Invited' ? 'accent' : 'neutral'}>{c.status}</Badge> },
]

/** A Client Admin's list of the people at their company who can use the portal. */
export function ColleaguesPage() {
  const { data: colleagues, isPending } = useQuery(colleaguesQuery)
  const { data: roles = [] } = useQuery(rolesQuery)
  const queryClient = useQueryClient()
  const invite = useMutation({
    mutationFn: async (body: components['schemas']['InviteColleagueRequest']) => (await api.POST('/api/portal/users', { body })).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: colleaguesQuery.queryKey }),
  })
  const [inviting, setInviting] = useState(false)

  return (
    <>
      <PageHeader
        title="Colleagues"
        description="People at your company who can sign in to this portal."
        actions={
          <Button variant="primary" onPress={() => setInviting(true)}>
            Invite colleague
          </Button>
        }
      />
      <DataTable label="Colleagues" columns={columns} rows={colleagues} rowKey={(c) => c.id} isLoading={isPending} empty="No colleagues yet." />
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
