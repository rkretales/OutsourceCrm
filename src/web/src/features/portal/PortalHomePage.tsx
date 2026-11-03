import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { api } from '@/api/client'
import { useMe } from '@/features/auth/session'
import { formatMoney } from '@/lib/format'

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`

/** What needs the client's attention, each item a link to where they deal with it. Areas they cannot open are left out. */
export function PortalHomePage() {
  const me = useMe()
  const { data } = useQuery({ queryKey: ['portal', 'home'], queryFn: async () => (await api.GET('/api/portal/home')).data! })
  const money = (v: number) => formatMoney(v, me.company.currency)

  const items: { to: string; text: string; urgent: boolean }[] = []
  if (data) {
    if (data.team != null)
      items.push({
        to: '/portal/team',
        text: `${plural(data.team, 'person', 'people')} on your team, ${data.startingSoon} starting soon`,
        urgent: false,
      })
    if (data.timesheetsToApprove != null)
      items.push({
        to: '/portal/timesheets',
        text: plural(data.timesheetsToApprove, 'timesheet to approve', 'timesheets to approve'),
        urgent: data.timesheetsToApprove > 0,
      })
    if (data.waitingOnYou != null)
      items.push({
        to: '/portal/requests',
        text: plural(data.waitingOnYou, 'request waiting on you', 'requests waiting on you'),
        urgent: data.waitingOnYou > 0,
      })
    if (data.openRequests != null)
      items.push({ to: '/portal/requests', text: plural(data.openRequests, 'open request', 'open requests'), urgent: false })
    if (data.candidatesToReview != null)
      items.push({
        to: '/portal/candidates',
        text: plural(data.candidatesToReview, 'candidate to review', 'candidates to review'),
        urgent: data.candidatesToReview > 0,
      })
    if (data.invoicesDue != null)
      items.push({
        to: '/portal/invoices',
        text: `${money(data.invoicesDue)} in invoices due` + (data.invoicesOverdue ? `, ${money(data.invoicesOverdue)} overdue` : ''),
        urgent: (data.invoicesOverdue ?? 0) > 0,
      })
  }

  return (
    <>
      <h1 className="text-xl font-semibold">Home</h1>
      <p className="mb-6 text-sm text-muted">
        {me.client?.name}: your account with {me.company.name}.
      </p>
      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <ul aria-label="Needs your attention" className="grid gap-3 sm:grid-cols-2">
          {items.map((item) => (
            <li key={item.text}>
              <Link
                to={item.to}
                className={[
                  'block rounded-lg border p-4 text-sm font-medium hover:border-accent',
                  item.urgent ? 'border-warn/50 bg-warn-soft' : 'border-line bg-surface',
                ].join(' ')}
              >
                {item.text}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
