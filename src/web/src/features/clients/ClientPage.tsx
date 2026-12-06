import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/permissions'
import { formatCountry } from '@/lib/format'
import { ClientContractsSection } from '@/features/contracts/ClientContractsSection'
import { ClientTeamSection } from '@/features/staff/ClientTeamSection'
import { AccountTeamDialog } from './AccountTeamDialog'
import { clientQuery, statusTone } from './api'
import { ClientDialog } from './ClientDialog'
import { ContactsSection } from './ContactsSection'
import { HealthSection } from './HealthSection'
import { PortalUsersSection } from './PortalUsersSection'

export function ClientPage({ clientId }: { clientId: string }) {
  const { data: client } = useSuspenseQuery(clientQuery(clientId))
  const canManage = useCan('clients.manage')
  const canSeeContracts = useCan('contracts.view')
  const canSeeStaff = useCan('staff.view')
  const [editingTeam, setEditingTeam] = useState(false)
  const [editingClient, setEditingClient] = useState(false)

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/clients" className="hover:text-ink hover:underline">
          Clients
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{client.name}</h1>
        <Badge tone={statusTone[client.status]}>{client.status}</Badge>
        {canManage && (
          <span className="ml-auto">
            <Button aria-label="Edit client" onPress={() => setEditingClient(true)}>
              Edit
            </Button>
          </span>
        )}
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <section aria-labelledby="details-heading" className="rounded-lg border border-line bg-surface p-5 lg:col-span-2">
          <h2 id="details-heading" className="mb-3 text-sm font-semibold">
            Details
          </h2>
          <dl className="grid grid-cols-[10rem_1fr] gap-y-2 text-sm">
            <dt className="text-muted">Industry</dt>
            <dd>{client.industry ?? '—'}</dd>
            <dt className="text-muted">Country</dt>
            <dd>{formatCountry(client.country) ?? '—'}</dd>
            <dt className="text-muted">Website</dt>
            <dd>
              {client.website ? (
                <a href={client.website} className="text-accent underline" target="_blank" rel="noreferrer">
                  {client.website}
                  <span className="sr-only"> (opens in a new tab)</span>
                </a>
              ) : (
                '—'
              )}
            </dd>
            <dt className="text-muted">Added</dt>
            <dd>{new Date(client.createdAt).toLocaleDateString()}</dd>
          </dl>
        </section>

        <div className="flex flex-col gap-6">
          <HealthSection client={client} />
          <section aria-labelledby="team-heading" className="rounded-lg border border-line bg-surface p-5">
            <div className="mb-3 flex items-center justify-between">
              <h2 id="team-heading" className="text-sm font-semibold">
                Account team
              </h2>
              {canManage && (
                <Button size="sm" variant="quiet" aria-label="Edit account team" onPress={() => setEditingTeam(true)}>
                  Edit
                </Button>
              )}
            </div>
            <ul aria-label="Account team" className="flex flex-col gap-2 text-sm">
              {client.accountTeam.map((person) => (
                <li key={person.id} className="flex items-center justify-between gap-2">
                  <span>
                    <span className="block font-medium">{person.displayName}</span>
                    <span className="block text-xs text-muted">{person.email}</span>
                  </span>
                  {person.id === client.accountManager.id && <Badge tone="accent">Account manager</Badge>}
                </li>
              ))}
            </ul>
          </section>
        </div>
      </div>
      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        <div className="flex flex-col gap-6 lg:col-span-2">
          {canSeeContracts && <ClientContractsSection clientId={client.id} />}
          {canSeeStaff && <ClientTeamSection clientId={client.id} />}
          <ContactsSection clientId={client.id} />
        </div>
        <PortalUsersSection clientId={client.id} />
      </div>
      {editingClient && <ClientDialog client={client} onClose={() => setEditingClient(false)} />}
      {editingTeam && <AccountTeamDialog client={client} onClose={() => setEditingTeam(false)} />}
    </>
  )
}
