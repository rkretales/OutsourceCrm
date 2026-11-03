import { useQuery } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/Badge'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { formatDate } from '@/lib/format'

type TeamMember = components['schemas']['TeamMember']

const columns: Column<TeamMember>[] = [
  { header: 'Name', cell: (m) => <span className="font-medium">{m.fullName}</span> },
  { header: 'Role', cell: (m) => m.roleTitle },
  { header: 'Started', cell: (m) => formatDate(m.startDate) },
  {
    header: 'Status',
    cell: (m) =>
      m.status === 'Pending' ? (
        <Badge tone="accent">Starting soon</Badge>
      ) : m.endDate ? (
        <Badge tone="warn">Leaving {formatDate(m.endDate)}</Badge>
      ) : (
        <Badge tone="ok">Working with you</Badge>
      ),
  },
]

/** The people placed with the client: who is working now, who starts soon and who is leaving. */
export function PortalTeamPage() {
  const { data, isPending } = useQuery({
    queryKey: ['portal', 'team'],
    queryFn: async () => (await api.GET('/api/portal/team')).data ?? [],
  })
  return (
    <>
      <PageHeader title="Your team" description="People placed with your business." />
      <DataTable
        label="Your team"
        columns={columns}
        rows={data}
        rowKey={(m) => m.deploymentId}
        isLoading={isPending}
        empty="No one is placed with you yet."
      />
    </>
  )
}
