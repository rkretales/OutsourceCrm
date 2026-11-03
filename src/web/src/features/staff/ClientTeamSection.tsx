import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/Badge'
import { formatDate } from '@/lib/format'
import { deploymentStatusTone, deploymentsQuery } from './api'

/** The people placed with a client now, on the client page. */
export function ClientTeamSection({ clientId }: { clientId: string }) {
  const { data, isPending } = useQuery(deploymentsQuery({ clientId, current: true, page: 1 }))
  const current = data?.items ?? []

  return (
    <section aria-labelledby="team-placed-heading" className="rounded-lg border border-line bg-surface p-5">
      <h2 id="team-placed-heading" className="mb-3 text-sm font-semibold">
        Placed staff
      </h2>
      {isPending ? (
        <p className="text-sm text-muted">Loading staff…</p>
      ) : current.length === 0 ? (
        <p className="text-sm text-muted">No one is placed with this client.</p>
      ) : (
        <ul aria-label="Placed staff" className="divide-y divide-line text-sm">
          {current.map((d) => (
            <li key={d.id} className="flex items-center justify-between gap-3 py-2.5">
              <span>
                <Link
                  to="/staff/$staffId"
                  params={{ staffId: d.staffMemberId }}
                  className="block font-medium hover:text-accent hover:underline"
                >
                  {d.staffName}
                </Link>
                <span className="block text-xs text-muted">
                  {d.roleTitle} · since {formatDate(d.startDate)}
                </span>
              </span>
              {d.status === 'Pending' && <Badge tone={deploymentStatusTone.Pending}>Starting {formatDate(d.startDate)}</Badge>}
            </li>
          ))}
        </ul>
      )}
      {data && data.total > current.length && (
        <Link to="/staff" className="mt-2 inline-block text-sm text-accent underline">
          All {data.total} placed staff
        </Link>
      )}
    </section>
  )
}
