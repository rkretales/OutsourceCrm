import { useQuery } from '@tanstack/react-query'
import { Link, type LinkProps } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { Badge } from '@/components/ui/Badge'
import { BarChart } from '@/components/ui/BarChart'
import { Icon, Monogram, type IconName } from '@/components/ui/Icons'
import { Sparkline } from '@/components/ui/Sparkline'
import { TrendPill } from '@/components/ui/TrendPill'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatMoney, formatMoneyCompact, percentChange } from '@/lib/format'
import { accountsQuery, financialQuery, healthTone, salesQuery, shortMonth, workforceQuery, type HealthColour } from './api'

const healthLabel: Record<HealthColour, string> = { Red: 'At risk', Amber: 'Watch', Green: 'Healthy' }

const stageFill = {
  Lead: 'bg-stage-lead',
  Qualified: 'bg-stage-qualified',
  Proposal: 'bg-stage-proposal',
  Negotiation: 'bg-stage-negotiation',
  Won: 'bg-ok',
  Lost: 'bg-danger',
}

/** How many clients the health list shows before pointing to the full list. */
const healthListLength = 6

/** The internal home: headline figures first, then one panel per dashboard the user may open. */
export function HomePage() {
  const { displayName } = useMe()
  const operational = useCan('reports.operational')
  const financial = useCan('reports.financial')
  const sales = useCan('pipeline.view')
  const nothing = !operational && !financial && !sales

  return (
    <>
      <div className="mb-6">
        <h1 className="text-2xl font-semibold">Home</h1>
        <p className="mt-1 text-sm text-muted">
          Good to see you, {displayName.split(' ')[0]}. {nothing ? 'Use the menu to get to your work.' : 'Here is where things stand today.'}
        </p>
      </div>
      {nothing ? (
        <div className="flex flex-col items-center rounded-lg border border-dashed border-line-strong/60 bg-surface px-6 py-12 text-center">
          <span className="mb-3 inline-flex size-10 items-center justify-center rounded-full bg-accent-soft text-accent">
            <Icon name="layers" className="size-5" />
          </span>
          <p className="font-medium text-ink">No dashboards for your role</p>
          <p className="mt-1 max-w-sm text-sm text-muted">Your work areas are in the menu. Dashboards appear here for roles that report on the business.</p>
        </div>
      ) : (
        <>
          <KeyFigures operational={operational} financial={financial} sales={sales} />
          <div className="grid grid-cols-1 gap-5 xl:grid-cols-2">
            {operational && <WorkforcePanel />}
            {operational && <AccountsPanel />}
            {financial && <FinancePanel />}
            {sales && <SalesPanel />}
          </div>
        </>
      )}
    </>
  )
}

interface Kpi {
  key: string
  label: string
  icon: IconName
  tone?: 'default' | 'warn' | 'danger'
  value?: ReactNode
  exact?: string
  hint?: ReactNode
  trend?: ReactNode
  visual?: ReactNode
}

const strip = { 1: 'lg:grid-cols-1', 2: 'lg:grid-cols-2', 3: 'lg:grid-cols-3', 4: 'lg:grid-cols-4' } as const

/** The executive strip: up to four headline figures, chosen from the dashboards the user can open. */
function KeyFigures({ operational, financial, sales }: { operational: boolean; financial: boolean; sales: boolean }) {
  const { company } = useMe()
  const { data: workforce } = useQuery({ ...workforceQuery, enabled: operational })
  const { data: accounts } = useQuery({ ...accountsQuery, enabled: operational })
  const { data: finance } = useQuery({ ...financialQuery, enabled: financial })
  const { data: pipeline } = useQuery({ ...salesQuery, enabled: sales })
  const compact = (v: number) => formatMoneyCompact(v, company.currency)
  const exact = (v: number) => formatMoney(v, company.currency)

  const lastRevenue = finance?.revenueByMonth.at(-1)
  const firstRevenue = finance?.revenueByMonth[0]
  const firstHeadcount = workforce?.headcountByMonth[0]
  const stageTotal = pipeline?.stages.reduce((sum, s) => sum + s.weightedValue, 0) ?? 0
  const overduePct = finance && finance.outstanding > 0 ? Math.round((finance.overdue / finance.outstanding) * 100) : 0
  const activeStages = pipeline?.stages.filter((s) => s.weightedValue > 0) ?? []

  const candidates: (Kpi & { allowed: boolean })[] = [
    {
      key: 'placed',
      allowed: operational,
      label: 'Placed staff',
      icon: 'users',
      value: workforce?.placed,
      hint: workforce && `${workforce.utilisationPercent}% utilised`,
      trend: workforce && (
        <TrendPill
          percent={percentChange(workforce.headcountByMonth.map((m) => m.count))}
          context={firstHeadcount ? `since ${shortMonth(firstHeadcount.month)}` : undefined}
        />
      ),
      visual: workforce && <Sparkline values={workforce.headcountByMonth.map((m) => m.count)} />,
    },
    {
      key: 'revenue',
      allowed: financial,
      label: 'Invoiced revenue',
      icon: 'receipt',
      value: lastRevenue && compact(lastRevenue.amount),
      exact: lastRevenue && exact(lastRevenue.amount),
      hint: lastRevenue && `In ${shortMonth(lastRevenue.month)}`,
      trend: finance && (
        <TrendPill
          percent={percentChange(finance.revenueByMonth.map((m) => m.amount))}
          context={firstRevenue ? `since ${shortMonth(firstRevenue.month)}` : undefined}
        />
      ),
      visual: finance && <Sparkline values={finance.revenueByMonth.map((m) => m.amount)} />,
    },
    {
      key: 'outstanding',
      allowed: financial,
      label: 'Outstanding',
      icon: 'wallet',
      tone: finance && finance.overdue > 0 ? 'danger' : 'default',
      value: finance && compact(finance.outstanding),
      exact: finance && exact(finance.outstanding),
      hint: finance && (
        <span className={finance.overdue > 0 ? 'font-medium text-danger' : undefined}>{`${compact(finance.overdue)} overdue`}</span>
      ),
      visual: finance && (
        <div>
          <ShareBar share={finance.outstanding > 0 ? finance.overdue / finance.outstanding : 0} tone="danger" />
          <div className="mt-1.5 flex flex-wrap items-center justify-between gap-x-1.5 gap-y-0.5 text-xs text-muted tabular-nums">
            <span className="whitespace-nowrap">{overduePct}% overdue</span>
            <span className="whitespace-nowrap">{100 - overduePct}% current</span>
          </div>
        </div>
      ),
    },
    {
      key: 'forecast',
      allowed: sales,
      label: 'Weighted forecast',
      icon: 'pipeline',
      value: pipeline && (
        <>
          {compact(pipeline.weightedForecast)}
          <span className="ml-0.5 font-sans text-sm font-medium text-muted">/mo</span>
        </>
      ),
      exact: pipeline && `${exact(pipeline.weightedForecast)} a month`,
      hint: pipeline && `${pipeline.openDeals} open ${pipeline.openDeals === 1 ? 'deal' : 'deals'}`,
      visual: pipeline && stageTotal > 0 && (
        <div className="@container">
          <div className="data-track flex h-2 gap-0.5 overflow-hidden rounded-full bg-surface">
            {activeStages.map((s) => (
              <div
                key={s.stage}
                className={`data-mark h-full ${stageFill[s.stage]}`}
                style={{ width: `${(s.weightedValue / stageTotal) * 100}%` }}
              />
            ))}
          </div>
          <div className="mt-1.5 grid grid-cols-1 gap-y-0.5 text-xs text-muted @[17rem]:grid-cols-[auto_1fr] @[17rem]:gap-x-3">
            {activeStages.map((s) => (
              <span key={s.stage} className="flex min-w-0 items-center gap-1 whitespace-nowrap">
                <span className={`data-mark size-2 shrink-0 rounded-full ${stageFill[s.stage]}`} />
                <span className="truncate">{s.stage}</span>
                <span className="ml-auto shrink-0 pl-1 font-medium text-ink tabular-nums">{compact(s.weightedValue)}</span>
              </span>
            ))}
          </div>
        </div>
      ),
    },
    {
      key: 'requests',
      allowed: operational,
      label: 'Open requests',
      icon: 'inbox',
      tone: accounts && accounts.requestsAtRiskOrBreached > 0 ? 'warn' : 'default',
      value: accounts?.openRequests,
      hint: accounts && (
        <span className={accounts.requestsAtRiskOrBreached > 0 ? 'font-medium text-warn' : undefined}>
          {`${accounts.requestsAtRiskOrBreached} at risk or breached`}
        </span>
      ),
    },
    {
      key: 'win-rate',
      allowed: sales,
      label: 'Win rate, 90 days',
      icon: 'trending',
      value: pipeline && `${pipeline.winRatePercent}%`,
      hint: pipeline && `${pipeline.won90Days} won · ${pipeline.lost90Days} lost`,
      visual: pipeline && <ShareBar share={pipeline.winRatePercent / 100} tone="ok" />,
    },
    {
      key: 'renewals',
      allowed: operational,
      label: 'Renewals due',
      icon: 'contract',
      value: accounts?.renewalsDue90Days,
      hint: 'In the next 90 days',
    },
    {
      key: 'utilisation',
      allowed: operational,
      label: 'Utilisation',
      icon: 'clock',
      value: workforce && `${workforce.utilisationPercent}%`,
      hint: workforce && `${workforce.onBench} on the bench`,
      visual: workforce && <ShareBar share={workforce.utilisationPercent / 100} tone="accent" />,
    },
  ]
  const figures = candidates.filter((c) => c.allowed).slice(0, 4)
  if (figures.length === 0) return null

  return (
    <dl aria-label="Key figures" className={`mb-5 grid grid-cols-2 gap-3 sm:gap-4 ${strip[figures.length as keyof typeof strip]}`}>
      {figures.map((figure) => {
        const kpiTone = figure.tone ?? 'default'
        const cardBorder =
          kpiTone === 'danger' ? 'border-danger/35' : kpiTone === 'warn' ? 'border-warn/35' : 'border-line'
        const iconTone = kpiTone === 'danger' ? 'text-danger' : kpiTone === 'warn' ? 'text-warn' : 'text-muted'
        const edgeFill = kpiTone === 'danger' ? 'bg-danger' : kpiTone === 'warn' ? 'bg-warn' : null
        return (
          <div
            key={figure.key}
            className={`relative flex min-w-0 flex-col overflow-hidden rounded-lg border bg-surface p-4 ${cardBorder}`}
          >
            {edgeFill && <span aria-hidden="true" className={`data-mark absolute inset-x-0 top-0 h-0.5 ${edgeFill}`} />}
            <dt className="flex items-center justify-between gap-2 text-xs font-medium text-muted">
              <span className="truncate">{figure.label}</span>
              <Icon name={figure.icon} className={`size-4 ${iconTone}`} />
            </dt>
            <dd className="mt-2 flex flex-col items-start gap-1 sm:flex-row sm:flex-wrap sm:items-baseline sm:gap-x-2">
              {figure.value == null ? (
                <span className="font-display text-2xl font-semibold text-muted">—</span>
              ) : figure.exact ? (
                <>
                  <span aria-hidden="true" title={figure.exact} className="font-display text-2xl font-semibold tabular-nums">
                    {figure.value}
                  </span>
                  <span className="sr-only">{figure.exact}</span>
                </>
              ) : (
                <span className="font-display text-2xl font-semibold tabular-nums">{figure.value}</span>
              )}
              {figure.trend}
            </dd>
            {figure.hint && <dd className="mt-0.5 truncate text-xs text-muted">{figure.hint}</dd>}
            {figure.visual && (
              <dd aria-hidden="true" className="mt-auto pt-3">
                {figure.visual}
              </dd>
            )}
          </div>
        )
      })}
    </dl>
  )
}

/** A thin share-of-whole bar for a stat tile. */
function ShareBar({ share, tone }: { share: number; tone: 'accent' | 'ok' | 'danger' }) {
  const fill = { accent: 'bg-accent', ok: 'bg-ok', danger: 'bg-danger' }[tone]
  return (
    <div className="data-track h-2 overflow-hidden rounded-full border border-line-strong bg-track">
      <div className={`data-mark h-full rounded-full ${fill}`} style={{ width: `${Math.min(100, Math.max(0, share * 100))}%` }} />
    </div>
  )
}

function Panel({ title, icon, children, link }: { title: string; icon: IconName; children: ReactNode; link?: ReactNode }) {
  const id = `panel-${title.toLowerCase()}`
  return (
    <section aria-labelledby={id} className="flex min-w-0 flex-col rounded-lg border border-line bg-surface p-5">
      <div className="mb-4 flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2.5">
          <span className="inline-flex size-8 shrink-0 items-center justify-center rounded-md bg-accent-soft text-accent">
            <Icon name={icon} />
          </span>
          <h2 id={id} className="truncate text-base font-semibold">
            {title}
          </h2>
        </div>
        {link}
      </div>
      {children}
    </section>
  )
}

/** A panel's way into the full page: a quiet pill with an arrow. */
function PanelLink({ to, children }: { to: LinkProps['to']; children: ReactNode }) {
  return (
    <Link
      to={to}
      className="group inline-flex shrink-0 items-center gap-1 rounded-full border border-line-strong px-2.5 py-1 text-xs font-medium text-accent transition-colors hover:border-accent hover:bg-accent-soft"
    >
      {children}
      <Icon name="arrowRight" className="size-3.5 transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none" />
    </Link>
  )
}

function Figure({
  label,
  value,
  exact,
  hint,
  tone = 'default',
}: {
  label: string
  value: ReactNode
  /** The full figure when `value` is shortened; shown on hover and read by screen readers. */
  exact?: string
  hint?: string
  tone?: 'default' | 'warn' | 'danger'
}) {
  const toneClass = tone === 'danger' ? 'text-danger' : tone === 'warn' ? 'text-warn' : 'text-ink'
  const tileClass =
    tone === 'danger'
      ? 'border-danger/35 bg-danger-soft/60'
      : tone === 'warn'
        ? 'border-warn/35 bg-warn-soft/60'
        : 'border-line bg-subtle/70'
  return (
    <div className={`min-w-0 rounded-md border px-3 py-2.5 ${tileClass}`}>
      <dt className="truncate text-xs text-muted">{label}</dt>
      <dd className={`mt-0.5 font-display text-xl font-semibold break-words tabular-nums ${toneClass}`}>
        {exact ? (
          <>
            <span aria-hidden="true" title={exact}>
              {value}
            </span>
            <span className="sr-only">{exact}</span>
          </>
        ) : (
          value
        )}
      </dd>
      {hint && <dd className="text-xs leading-snug text-pretty text-muted">{hint}</dd>}
    </div>
  )
}

function Loading() {
  return (
    <div aria-busy="true" className="flex flex-1 flex-col gap-3">
      <p className="sr-only">Loading…</p>
      <div className="grid grid-cols-2 gap-3">
        {[0, 1, 2, 3].map((i) => (
          <div key={i} className="h-16 animate-pulse rounded-md bg-subtle motion-reduce:animate-none" />
        ))}
      </div>
      <div className="h-40 animate-pulse rounded-md bg-subtle motion-reduce:animate-none" />
    </div>
  )
}

function WorkforcePanel() {
  const { data } = useQuery(workforceQuery)
  return (
    <Panel title="Workforce" icon="users" link={<PanelLink to="/staff/bench">Bench</PanelLink>}>
      {!data ? (
        <Loading />
      ) : (
        <>
          <dl className="mb-5 grid grid-cols-2 gap-3">
            <Figure label="Starting soon" value={data.startingSoon} hint="Scheduled placements" />
            <Figure label="On the bench" value={data.onBench} hint={`${data.averageDaysOnBench} days on average`} />
            <Figure label="Utilisation" value={`${data.utilisationPercent}%`} hint="Of placeable staff" />
            <Figure label="Attrition, 90d" value={`${data.attrition90DaysPercent}%`} hint="Leavers over headcount" />
          </dl>
          <BarChart
            variant="area"
            title="Headcount"
            caption="Placed staff at each month end"
            bars={data.headcountByMonth.map((m) => ({ label: shortMonth(m.month), value: m.count }))}
            format={(v) => `${v} people`}
            axisFormat={(v) => `${v}`}
          />
        </>
      )}
    </Panel>
  )
}

function AccountsPanel() {
  const { data } = useQuery(accountsQuery)
  const totalClients = data?.clients.length ?? 0
  const shown = data?.clients.slice(0, healthListLength) ?? []
  const more = totalClients - shown.length
  return (
    <Panel title="Accounts" icon="building" link={<PanelLink to="/requests">Requests</PanelLink>}>
      {!data ? (
        <Loading />
      ) : (
        <>
          <dl className="mb-5 grid grid-cols-2 gap-3">
            <Figure label="Open requests" value={data.openRequests} hint="Unfinished, all clients" />
            <Figure
              label="At risk or breached"
              value={data.requestsAtRiskOrBreached}
              tone={data.requestsAtRiskOrBreached > 0 ? 'warn' : 'default'}
              hint="Open requests by SLA"
            />
            <Figure
              label="SLA breaches, 30 days"
              value={data.breaches30Days}
              tone={data.breaches30Days > 0 ? 'danger' : 'default'}
              hint="Response or resolution"
            />
            <Figure
              label="Renewals due, 90 days"
              value={data.renewalsDue90Days}
              tone={data.renewalsDue90Days > 0 ? 'warn' : 'default'}
              hint="Contracts ending soon"
            />
          </dl>
          <div className="mb-2 flex items-baseline justify-between gap-2">
            <h3 className="text-xs font-medium text-muted">Client health</h3>
            <span className="text-xs text-muted">Needing attention first</span>
          </div>
          <ul aria-label="Client health" className="divide-y divide-line rounded-md border border-line text-sm">
            {shown.map((c) => (
              <li key={c.clientId} className="flex items-center gap-3 px-3 py-2.5">
                <Monogram name={c.name} size="sm" tone={c.colour === 'Green' ? 'neutral' : 'info'} />
                <span className="min-w-0 flex-1">
                  <Link
                    to="/clients/$clientId"
                    params={{ clientId: c.clientId }}
                    className="block truncate font-medium text-ink hover:text-accent hover:underline"
                  >
                    {c.name}
                  </Link>
                  {c.reasons.length > 0 && <span className="block text-xs text-muted sm:truncate">{c.reasons.join(' · ')}</span>}
                </span>
                <Badge tone={healthTone[c.colour]}>{healthLabel[c.colour]}</Badge>
              </li>
            ))}
          </ul>
          {more > 0 && (
            <Link
              to="/clients"
              className="group mt-2.5 inline-flex items-center gap-1 self-start text-xs font-medium text-accent hover:underline"
            >
              <span>All {totalClients} clients</span>
              <Icon name="arrowRight" className="size-3.5 transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none" />
            </Link>
          )}
        </>
      )}
    </Panel>
  )
}

function FinancePanel() {
  const { company } = useMe()
  const { data } = useQuery(financialQuery)
  const money = (v: number) => formatMoney(v, company.currency)
  const compact = (v: number) => formatMoneyCompact(v, company.currency)
  const yearTotal = data?.revenueByMonth.reduce((sum, m) => sum + m.amount, 0) ?? 0
  const yearAverage = data && data.revenueByMonth.length > 0 ? yearTotal / data.revenueByMonth.length : 0
  const overduePct = data && data.outstanding > 0 ? Math.round((data.overdue / data.outstanding) * 100) : 0
  return (
    <Panel title="Finance" icon="wallet" link={<PanelLink to="/invoices">Invoices</PanelLink>}>
      {!data ? (
        <Loading />
      ) : (
        <>
          <dl className="mb-5 grid grid-cols-2 gap-3">
            <Figure
              label="Overdue invoices"
              value={compact(data.overdue)}
              exact={money(data.overdue)}
              tone={data.overdue > 0 ? 'danger' : 'default'}
              hint={data.outstanding > 0 ? `${overduePct}% of receivables` : 'Past the due date'}
            />
            {data.lastMonth.marginPercent != null ? (
              <>
                <Figure
                  label="Gross margin"
                  value={`${data.lastMonth.marginPercent}%`}
                  hint={`${compact(data.lastMonth.margin ?? 0)} in ${shortMonth(data.lastMonth.month)}`}
                />
                <Figure
                  label={`Staff cost, ${shortMonth(data.lastMonth.month)}`}
                  value={compact(data.lastMonth.staffCost ?? 0)}
                  exact={money(data.lastMonth.staffCost ?? 0)}
                  hint="Direct delivery cost"
                />
                <Figure
                  label="Invoiced, 12 months"
                  value={compact(yearTotal)}
                  exact={money(yearTotal)}
                  hint={`${compact(yearAverage)}/mo average`}
                />
              </>
            ) : (
              <>
                <Figure
                  label="Current receivables"
                  value={compact(Math.max(0, data.outstanding - data.overdue))}
                  exact={money(Math.max(0, data.outstanding - data.overdue))}
                  hint="Issued, within terms"
                />
                <Figure
                  label="Monthly average"
                  value={`${compact(yearAverage)}/mo`}
                  exact={`${money(yearAverage)} a month`}
                  hint={`Across ${data.revenueByMonth.length} months`}
                />
                <Figure label="Invoiced, 12 months" value={compact(yearTotal)} exact={money(yearTotal)} hint="All clients" />
              </>
            )}
          </dl>
          <BarChart
            variant="bar"
            title="Invoiced revenue"
            caption="Invoices raised each month"
            bars={data.revenueByMonth.map((m) => ({ label: shortMonth(m.month), value: m.amount }))}
            format={money}
            axisFormat={compact}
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
  const compact = (v: number) => formatMoneyCompact(v, company.currency)
  const largest = Math.max(...(data?.stages.map((s) => s.monthlyValue) ?? []), 1)
  const activeStageCount = data?.stages.filter((s) => s.count > 0).length ?? 0
  return (
    <Panel title="Sales" icon="pipeline" link={<PanelLink to="/pipeline">Pipeline</PanelLink>}>
      {!data ? (
        <Loading />
      ) : (
        <>
          <dl className="mb-5 grid grid-cols-2 gap-3">
            <Figure
              label="Open deals"
              value={data.openDeals}
              hint={`Across ${activeStageCount} active ${activeStageCount === 1 ? 'stage' : 'stages'}`}
            />
            <Figure
              label="Open monthly value"
              value={`${compact(data.openMonthlyValue)}/mo`}
              exact={`${money(data.openMonthlyValue)} a month`}
              hint="Unweighted pipeline"
            />
            <Figure label="Won, 90 days" value={data.won90Days} hint={`${compact(data.wonMonthlyValue90Days)}/mo closed`} />
            <Figure label="Win rate, 90d" value={`${data.winRatePercent}%`} hint={`${data.lost90Days} lost in 90 days`} />
          </dl>
          <div className="mb-2 flex items-baseline justify-between gap-2">
            <h3 className="text-xs font-medium text-muted">Pipeline by stage</h3>
            <span className="text-xs text-muted">Weighted · full /mo</span>
          </div>
          <ul aria-label="Pipeline by stage" className="flex flex-col gap-3.5 rounded-md border border-line p-3.5">
            {data.stages.map((s) => (
              <li key={s.stage} className="text-sm">
                <div className="mb-1.5 flex flex-col gap-0.5 sm:flex-row sm:flex-wrap sm:items-baseline sm:justify-between sm:gap-x-2">
                  <span className="flex items-center gap-2">
                    <span className="font-medium text-ink">{s.stage}</span>
                    <span className="rounded-full border border-line bg-subtle px-1.5 text-xs font-medium text-muted tabular-nums">
                      {s.probabilityPercent}%
                    </span>
                    <span className="text-xs text-muted tabular-nums">
                      {s.count} {s.count === 1 ? 'deal' : 'deals'}
                    </span>
                  </span>
                  <span className="flex items-baseline gap-1.5 whitespace-nowrap tabular-nums">
                    <span className="font-medium text-ink" title={`${money(s.weightedValue)} weighted a month`}>
                      {compact(s.weightedValue)}/mo
                    </span>
                    <span className="text-xs text-muted" title={`${money(s.monthlyValue)} full monthly value`}>
                      · {compact(s.monthlyValue)} full
                    </span>
                  </span>
                </div>
                <div aria-hidden="true" className="relative h-2.5 w-full">
                  {s.monthlyValue > 0 && (
                    <div
                      className="data-track relative h-full overflow-hidden rounded-full border border-line-strong bg-subtle"
                      style={{ width: `${(s.monthlyValue / largest) * 100}%` }}
                    >
                      {s.weightedValue > 0 && (
                        <div
                          className={`data-mark h-full ${stageFill[s.stage]} ${s.weightedValue < s.monthlyValue ? 'border-r border-surface' : ''}`}
                          style={{ width: `${(s.weightedValue / s.monthlyValue) * 100}%` }}
                        />
                      )}
                    </div>
                  )}
                </div>
              </li>
            ))}
          </ul>
          <div className="mt-2.5 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-muted">
            <span className="inline-flex items-center gap-1.5">
              <span aria-hidden="true" className="data-mark inline-flex h-2.5 w-6 overflow-hidden rounded-full">
                <span className="flex-1 bg-stage-lead" />
                <span className="flex-1 bg-stage-qualified" />
                <span className="flex-1 bg-stage-proposal" />
                <span className="flex-1 bg-stage-negotiation" />
              </span>
              Weighted value
            </span>
            <span className="inline-flex items-center gap-1.5">
              <span aria-hidden="true" className="data-track inline-block h-2.5 w-6 rounded-full border border-line-strong bg-subtle" />
              Full monthly value
            </span>
          </div>
        </>
      )}
    </Panel>
  )
}
