import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/Badge'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { formatDate } from '@/lib/format'
import { contractTitle, renewalsDueQuery, type RenewalWindow } from './api'

const windows = [
  { value: '30', label: '30 days' },
  { value: '60', label: '60 days' },
  { value: '90', label: '90 days' },
]

/** Contracts ending soon, soonest first: the account team's renewal to-do list. */
export function RenewalsDue({ window, onWindowChange }: { window: RenewalWindow; onWindowChange: (window: RenewalWindow) => void }) {
  const { data: due, isPending } = useQuery(renewalsDueQuery(window))

  return (
    <section aria-labelledby="renewals-heading" className="mb-6 rounded-lg border border-line bg-surface p-5">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <h2 id="renewals-heading" className="text-sm font-semibold">
          Renewals due
        </h2>
        <SegmentedControl
          label="Ending within"
          options={windows}
          value={String(window)}
          onChange={(next) => onWindowChange(Number(next) as RenewalWindow)}
        />
      </div>
      {isPending ? (
        <p className="text-sm text-muted">Loading renewals…</p>
      ) : !due || due.length === 0 ? (
        <p className="text-sm text-muted">No contracts end in the next {window} days.</p>
      ) : (
        <ul aria-label="Renewals due" className="divide-y divide-line text-sm">
          {due.map((contract) => (
            <li
              key={contract.id}
              aria-label={`${contract.clientName}, ${contractTitle(contract)}`}
              className="flex flex-wrap items-center justify-between gap-3 py-2.5"
            >
              <span>
                <Link
                  to="/contracts/$contractId"
                  params={{ contractId: contract.id }}
                  className="block font-medium hover:text-accent hover:underline"
                >
                  {contract.clientName}
                </Link>
                <span className="block text-xs text-muted">
                  {contractTitle(contract)} · ends {formatDate(contract.endDate)}
                </span>
              </span>
              <span className="flex items-center gap-2">
                <span className="text-muted">{contract.autoRenew ? 'Renews automatically' : 'Manual renewal'}</span>
                <Badge tone={contract.daysLeft <= 30 ? 'warn' : 'neutral'}>
                  {contract.daysLeft === 0 ? 'Ends today' : `${contract.daysLeft} days left`}
                </Badge>
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
