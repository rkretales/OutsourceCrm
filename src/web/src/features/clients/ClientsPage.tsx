import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SearchField } from '@/components/ui/SearchField'
import { useCan } from '@/features/auth/permissions'
import { useDebouncedValue } from '@/lib/useDebouncedValue'
import { clientsQuery, statusTone, type ClientListItem } from './api'
import { ClientDialog } from './ClientDialog'

const columns: Column<ClientListItem>[] = [
  {
    header: 'Client',
    cell: (c) => (
      <Link to="/clients/$clientId" params={{ clientId: c.id }} className="font-medium text-ink hover:text-accent hover:underline">
        {c.name}
      </Link>
    ),
  },
  { header: 'Status', cell: (c) => <Badge tone={statusTone[c.status]}>{c.status}</Badge> },
  { header: 'Industry', cell: (c) => c.industry ?? <span className="text-muted">—</span> },
  { header: 'Country', cell: (c) => c.country ?? <span className="text-muted">—</span> },
  { header: 'Account manager', cell: (c) => c.accountManager.displayName },
]

interface ClientsPageProps {
  search: string
  page: number
  /** The route owns these in the address bar; the page asks it to change them. */
  onChange: (next: { search: string; page: number }) => void
}

export function ClientsPage({ search, page, onChange }: ClientsPageProps) {
  const canManage = useCan('clients.manage')
  const [text, setText] = useState(search)
  const [creating, setCreating] = useState(false)
  const debouncedText = useDebouncedValue(text)
  const { data, isPending } = useQuery(clientsQuery({ page, search }))

  // Typing updates the box at once; the address (and so the query) follows once typing pauses.
  useEffect(() => {
    if (debouncedText !== search) onChange({ search: debouncedText, page: 1 })
  }, [debouncedText, search, onChange])

  return (
    <>
      <PageHeader
        title="Clients"
        description="Businesses that buy staff from the company, and prospects that might."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setCreating(true)}>
              New client
            </Button>
          )
        }
      />
      <div className="mb-3">
        <SearchField label="Search clients" value={text} onChange={setText} />
      </div>
      <DataTable
        label="Clients"
        columns={columns}
        rows={data?.items}
        rowKey={(c) => c.id}
        isLoading={isPending}
        empty={search ? 'No clients match that search.' : 'No clients yet.'}
      />
      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={(next) => onChange({ search, page: next })} />
      )}
      {creating && <ClientDialog onClose={() => setCreating(false)} />}
    </>
  )
}
