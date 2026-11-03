import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { useCan } from '@/features/auth/permissions'
import { formatDate } from '@/lib/format'
import { contractStatusTone, contractsQuery, contractTitle } from './api'
import { ContractDialog } from './ContractDialog'

/** A client's contracts, on the client page. A client rarely has more than a handful, so only the first page is shown. */
export function ClientContractsSection({ clientId }: { clientId: string }) {
  const { data, isPending } = useQuery(contractsQuery({ page: 1, clientId }))
  const canManage = useCan('contracts.manage')
  const [creating, setCreating] = useState(false)
  const contracts = data?.items ?? []

  return (
    <section aria-labelledby="contracts-heading" className="rounded-lg border border-line bg-surface p-5">
      <div className="mb-3 flex items-center justify-between">
        <h2 id="contracts-heading" className="text-sm font-semibold">
          Contracts
        </h2>
        {canManage && (
          <Button size="sm" variant="quiet" onPress={() => setCreating(true)}>
            New contract
          </Button>
        )}
      </div>
      {isPending ? (
        <p className="text-sm text-muted">Loading contracts…</p>
      ) : contracts.length === 0 ? (
        <p className="text-sm text-muted">No contracts yet.</p>
      ) : (
        <ul aria-label="Contracts" className="divide-y divide-line text-sm">
          {contracts.map((contract) => (
            <li key={contract.id} className="flex items-center justify-between gap-3 py-2.5">
              <span>
                <Link
                  to="/contracts/$contractId"
                  params={{ contractId: contract.id }}
                  className="block font-medium hover:text-accent hover:underline"
                >
                  {contractTitle(contract)}
                </Link>
                <span className="block text-xs text-muted">
                  {formatDate(contract.startDate)} to {contract.endDate ? formatDate(contract.endDate) : 'open-ended'}
                </span>
              </span>
              <Badge tone={contractStatusTone[contract.status]}>{contract.status}</Badge>
            </li>
          ))}
        </ul>
      )}
      {data && data.total > contracts.length && (
        <Link to="/contracts" className="mt-2 inline-block text-sm text-accent underline">
          All {data.total} contracts
        </Link>
      )}
      {creating && <ContractDialog clientId={clientId} onClose={() => setCreating(false)} />}
    </section>
  )
}
