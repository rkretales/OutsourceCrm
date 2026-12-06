import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useEffect, useMemo, useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column, type SortState } from '@/components/ui/DataTable'
import { Monogram } from '@/components/ui/Icons'
import { MetricStrip } from '@/components/ui/MetricStrip'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SearchField } from '@/components/ui/SearchField'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useCan } from '@/features/auth/permissions'
import { formatCountry } from '@/lib/format'
import { useDebouncedValue } from '@/lib/useDebouncedValue'
import { clientsQuery, statusTone, type ClientListItem } from './api'
import { ClientDialog } from './ClientDialog'

type StatusFilter = 'all' | 'Active' | 'Prospect'

const columns: Column<ClientListItem>[] = [
  {
    header: 'Client',
    sortKey: 'name',
    cell: (c) => (
      <span className="flex items-center gap-3">
        <Monogram name={c.name} size="sm" tone={c.status === 'Active' ? 'accent' : c.status === 'Prospect' ? 'info' : 'neutral'} />
        <Link
          to="/clients/$clientId"
          params={{ clientId: c.id }}
          className="font-medium text-ink underline-offset-2 transition-colors group-hover:text-accent group-hover:underline hover:text-accent hover:underline"
        >
          {c.name}
        </Link>
      </span>
    ),
  },
  { header: 'Status', sortKey: 'status', cellClassName: 'whitespace-nowrap', cell: (c) => <Badge tone={statusTone[c.status]}>{c.status}</Badge> },
  { header: 'Industry', sortKey: 'industry', cell: (c) => c.industry ?? <span className="text-muted">—</span> },
  {
    header: 'Country',
    sortKey: 'country',
    cellClassName: 'whitespace-nowrap',
    cell: (c) => formatCountry(c.country) ?? <span className="text-muted">—</span>,
  },
  { header: 'Account manager', sortKey: 'accountManager', cellClassName: 'whitespace-nowrap', cell: (c) => c.accountManager.displayName },
]

function sortValue(client: ClientListItem, key: string) {
  switch (key) {
    case 'name':
      return client.name
    case 'status':
      return client.status
    case 'industry':
      return client.industry ?? ''
    case 'country':
      return formatCountry(client.country) ?? ''
    case 'accountManager':
      return client.accountManager.displayName
    default:
      return ''
  }
}

interface ClientsPageProps {
  search: string
  page: number
  /** The route owns these in the address bar; the page asks it to change them. */
  onChange: (next: { search: string; page: number }) => void
}

export function ClientsPage({ search, page, onChange }: ClientsPageProps) {
  const canManage = useCan('clients.manage')
  const [text, setText] = useState(search)
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('all')
  const [sort, setSort] = useState<SortState | null>(null)
  const [creating, setCreating] = useState(false)
  const debouncedText = useDebouncedValue(text)
  const { data, isPending } = useQuery(clientsQuery({ page, search }))
  const navigate = useNavigate()
  const items = useMemo(() => data?.items ?? [], [data?.items])
  const partial = data != null && data.total > items.length
  const scope = partial ? 'On this page' : search ? 'Matching the search' : undefined

  const visibleRows = useMemo(() => {
    const filtered = statusFilter === 'all' ? items : items.filter((c) => c.status === statusFilter)
    if (!sort) return filtered
    const factor = sort.direction === 'asc' ? 1 : -1
    return [...filtered].sort((a, b) => sortValue(a, sort.key).localeCompare(sortValue(b, sort.key)) * factor)
  }, [items, statusFilter, sort])

  // Typing updates the box at once; the address (and so the query) follows once typing pauses.
  useEffect(() => {
    if (debouncedText !== search) onChange({ search: debouncedText, page: 1 })
  }, [debouncedText, search, onChange])

  return (
    <>
      <PageHeader
        title="Clients"
        description="Active client accounts, prospects, and assigned account managers."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setCreating(true)}>
              New client
            </Button>
          )
        }
      />
      {data && (
        <MetricStrip
          label="Client summary"
          metrics={[
            { label: 'Active clients', value: items.filter((c) => c.status === 'Active').length, icon: 'building', tone: 'accent', hint: scope ?? 'Buying staff today' },
            { label: 'Prospects', value: items.filter((c) => c.status === 'Prospect').length, icon: 'trending', tone: 'info', hint: scope ?? 'Not yet signed' },
            {
              label: 'Account managers',
              value: new Set(items.map((c) => c.accountManager.id)).size,
              icon: 'users',
              hint: scope ?? 'Looking after these accounts',
            },
          ]}
        />
      )}
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <SearchField label="Search clients" value={text} onChange={setText} />
        <SegmentedControl
          label="Filter by status"
          options={[
            { value: 'all', label: 'All' },
            { value: 'Active', label: 'Active' },
            { value: 'Prospect', label: 'Prospect' },
          ]}
          value={statusFilter}
          onChange={(next) => setStatusFilter(next as StatusFilter)}
        />
      </div>
      <DataTable
        label="Clients"
        columns={columns}
        rows={data ? visibleRows : undefined}
        rowKey={(c) => c.id}
        isLoading={isPending}
        empty={
          search && statusFilter === 'all'
            ? 'No clients match that search.'
            : statusFilter !== 'all'
              ? 'No clients match that filter.'
              : 'No clients yet.'
        }
        total={statusFilter === 'all' ? data?.total : visibleRows.length}
        noun="clients"
        sort={sort}
        onSortChange={setSort}
        onRowClick={(c) => navigate({ to: '/clients/$clientId', params: { clientId: c.id } })}
      />
      {data && (
        <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={(next) => onChange({ search, page: next })} />
      )}
      {creating && <ClientDialog onClose={() => setCreating(false)} />}
    </>
  )
}
