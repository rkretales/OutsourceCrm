import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { Badge } from '@/components/ui/Badge'
import { BarChart } from '@/components/ui/BarChart'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatMoney } from '@/lib/format'
import { accountsQuery, financialQuery, healthTone, salesQuery, shortMonth, workforceQuery } from './api'

/** The internal home: one panel per dashboard the user may open, figures first. */
export function HomePage() {
  const { displayName } = useMe()
  const operational = useCan('reports.operational')
  const financial = useCan('reports.financial')
  const sales = useCan('pipeline.view')
  const nothing = !operational && !financial && !sales

  return (
    <>
      <h1 className="mb-1 text-xl font-semibold">Home</h1>
      <p className="mb-6 text-sm text-muted">
        Good to see you, {displayName.split(' ')[0]}. {nothing ? 'Use the menu to get to your work.' : 'Here is where things stand today.'}
      </p>
      <div className="grid gap-6 xl:grid-cols-2">
        {operational && <WorkforcePanel />}
        {operational && <AccountsPanel />}
        {financial && <FinancePanel />}
        {sales && <SalesPanel />}
      </div>
    </>
  )
}

function Panel({ title, children, link }: { title: string; children: ReactNode; link?: ReactNode }) {
  const id = `panel-${title.toLowerCase()}`
  return (
    <section aria-labelledby={id} className="rounded-lg border border-line bg-surface p-5">
      <div className="mb-4 flex items-baseline justify-between gap-3">
        <h2 id={id} className="text-sm font-semibold">
          {title}
        </h2>
        {link}
      </div>
      {children}
    </section>
  )
}

function Figure({
  label,
  value,
  hint,
  tone = 'default',
}: {
  label: string
  value: ReactNode
  hint?: string
  tone?: 'default' | 'warn' | 'danger'
}) {
  const toneClass = tone === 'danger' ? 'text-danger' : tone === 'warn' ? 'text-warn' : 'text-ink'
  return (
    // Tiles wrap to the next row before a figure is squeezed; a very long amount breaks rather than overlapping its neighbour.
    <div className="min-w-0">
      <dt className="text-xs text-muted">{label}</dt>
      <dd className={`font-display text-2xl font-semibold break-words tabular-nums ${toneClass}`}>{value}</dd>
      {hint && <dd className="text-xs text-muted">{hint}</dd>}
    </div>
  )
}

function WorkforcePanel() {
  const { data } = useQuery(workforceQuery)
  return (
    <Panel
      title="Workforce"
      link={
        <Link to="/staff/bench" className="text-xs text-accent underline">
          Bench
        </Link>
      }
    >
      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <>
          <dl className="mb-4 grid grid-cols-[repeat(auto-fit,minmax(10rem,1fr))] gap-4">
            <Figure label="Placed" value={data.placed} hint={`${data.startingSoon} starting soon`} />
            <Figure label="On the bench" value={data.onBench} hint={`${data.averageDaysOnBench} days on average`} />
            <Figure label="Utilisation" value={`${data.utilisationPercent}%`} />
            <Figure label="Attrition, 90 days" value={`${data.attrition90DaysPercent}%`} />
          </dl>
          <BarChart
            title="Headcount"
            bars={data.headcountByMonth.map((m) => ({ label: shortMonth(m.month), value: m.count }))}
            format={(v) => `${v} people`}
          />
        </>
      )}
    </Panel>
  )
}

function AccountsPanel() {
  const { data } = useQuery(accountsQuery)
  return (
    <Panel
      title="Accounts"
      link={
        <Link to="/requests" className="text-xs text-accent underline">
          Requests
        </Link>
      }
    >
      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <>
          <dl className="mb-4 grid grid-cols-[repeat(auto-fit,minmax(10rem,1fr))] gap-4">
            <Figure label="Open requests" value={data.openRequests} hint={`${data.requestsAtRiskOrBreached} at risk or breached`} />
            <Figure label="SLA breaches, 30 days" value={data.breaches30Days} tone={data.breaches30Days > 0 ? 'danger' : 'default'} />
            <Figure label="Renewals due, 90 days" value={data.renewalsDue90Days} tone={data.renewalsDue90Days > 0 ? 'warn' : 'default'} />
          </dl>
          <ul aria-label="Client health" className="divide-y divide-line text-sm">
            {data.clients.map((c) => (
              <li key={c.clientId} className="flex items-start justify-between gap-3 py-2">
                <span>
                  <Link to="/clients/$clientId" params={{ clientId: c.clientId }} className="font-medium hover:text-accent hover:underline">
                    {c.name}
                  </Link>
                  {c.reasons.length > 0 && <span className="block text-xs text-muted">{c.reasons.join(' · ')}</span>}
                </span>
                <Badge tone={healthTone[c.colour]}>{c.colour}</Badge>
              </li>
            ))}
          </ul>
        </>
      )}
    </Panel>
  )
}

function FinancePanel() {
  const { company } = useMe()
  const { data } = useQuery(financialQuery)
  const money = (v: number) => formatMoney(v, company.currency)
  return (
    <Panel
      title="Finance"
      link={
        <Link to="/invoices" className="text-xs text-accent underline">
          Invoices
        </Link>
      }
    >
      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <>
          <dl className="mb-4 grid grid-cols-[repeat(auto-fit,minmax(10rem,1fr))] gap-4">
            <Figure label="Outstanding" value={money(data.outstanding)} />
            <Figure label="Overdue" value={money(data.overdue)} tone={data.overdue > 0 ? 'danger' : 'default'} />
            <Figure label={`Seat billing, ${shortMonth(data.lastMonth.month)}`} value={money(data.lastMonth.billable)} />
            {data.lastMonth.marginPercent != null && (
              <Figure label="Gross margin" value={`${data.lastMonth.marginPercent}%`} hint={money(data.lastMonth.margin ?? 0)} />
            )}
          </dl>
          <BarChart
            title="Invoiced revenue"
            bars={data.revenueByMonth.map((m) => ({ label: shortMonth(m.month), value: m.amount }))}
            format={money}
          />
        </>
      )}
    </Panel>
  )
}

function SalesPanel() {
  const { company } = useMe()
  const { data } = useQuery(salesQuery)
  const money = (v: number) => formatMoney(v, company.currency)
  return (
    <Panel
      title="Sales"
      link={
        <Link to="/pipeline" className="text-xs text-accent underline">
          Pipeline
        </Link>
      }
    >
      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <dl className="grid grid-cols-[repeat(auto-fit,minmax(10rem,1fr))] gap-4">
          <Figure label="Weighted forecast" value={money(data.weightedForecast)} hint="a month" />
          <Figure label="Open deals" value={data.openDeals} hint={`${money(data.openMonthlyValue)} a month`} />
          <Figure label="Won, 90 days" value={data.won90Days} hint={`${money(data.wonMonthlyValue90Days)} a month`} />
          <Figure label="Win rate, 90 days" value={`${data.winRatePercent}%`} />
        </dl>
      )}
    </Panel>
  )
}
