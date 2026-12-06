import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { api } from '@/api/client'
import { Badge } from '@/components/ui/Badge'
import { Icon, Monogram, type IconName } from '@/components/ui/Icons'
import { useMe } from '@/features/auth/session'
import { formatMoney, formatMoneyCompact } from '@/lib/format'

const noun = (n: number, one: string, many: string) => (n === 1 ? one : many)

type AttentionTone = 'danger' | 'warn' | 'info' | 'ok'

const attentionRank: Record<AttentionTone, number> = { danger: 0, warn: 1, info: 2, ok: 3 }

interface AttentionItem {
  to: string
  icon: IconName
  /** The big figure, such as "2" or "$18.6k". */
  figure: string
  /** The rest of the sentence after the figure; with it, this is the link's accessible name. */
  text: string
  /** The exact amount when `figure` is shortened. */
  exact?: string
  detail?: string
  urgent: boolean
  urgentTag?: string
  urgentTone?: AttentionTone
  action: 'Review' | 'View'
}

/** What needs the client's attention, each item a link to where they deal with it. Areas they cannot open are left out. */
export function PortalHomePage() {
  const me = useMe()
  const { data } = useQuery({ queryKey: ['portal', 'home'], queryFn: async () => (await api.GET('/api/portal/home')).data! })
  const money = (v: number) => formatMoney(v, me.company.currency)
  const compact = (v: number) => formatMoneyCompact(v, me.company.currency)
  const clientName = me.client?.name ?? me.company.name
  const workingNow = data?.team != null ? Math.max(0, data.team - (data.startingSoon ?? 0)) : 0
  const startingSoon = data?.startingSoon ?? 0
  const withAccountTeam = data?.openRequests != null && data?.waitingOnYou != null ? Math.max(0, data.openRequests - data.waitingOnYou) : 0

  const items: AttentionItem[] = []
  if (data) {
    if (data.timesheetsToApprove != null)
      items.push({
        to: '/portal/timesheets',
        icon: 'clock',
        figure: String(data.timesheetsToApprove),
        text: noun(data.timesheetsToApprove, 'timesheet to approve', 'timesheets to approve'),
        detail: 'Hours your team logged this period',
        urgent: data.timesheetsToApprove > 0,
        urgentTag: 'Due this period',
        urgentTone: 'info',
        action: 'Review',
      })
    if (data.waitingOnYou != null)
      items.push({
        to: '/portal/requests',
        icon: 'message',
        figure: String(data.waitingOnYou),
        text: noun(data.waitingOnYou, 'request waiting on you', 'requests waiting on you'),
        detail: 'The SLA clock is paused until you reply',
        urgent: data.waitingOnYou > 0,
        urgentTag: 'SLA paused',
        urgentTone: 'warn',
        action: 'Review',
      })
    if (data.candidatesToReview != null)
      items.push({
        to: '/portal/candidates',
        icon: 'idCard',
        figure: String(data.candidatesToReview),
        text: noun(data.candidatesToReview, 'candidate to review', 'candidates to review'),
        detail: 'Shortlisted for your open positions',
        urgent: data.candidatesToReview > 0,
        urgentTag: 'Shortlisted',
        urgentTone: 'ok',
        action: 'Review',
      })
    if (data.invoicesDue != null)
      items.push({
        to: '/portal/invoices',
        icon: 'receipt',
        figure: compact(data.invoicesDue),
        exact: money(data.invoicesDue),
        text: 'in invoices due',
        detail: data.invoicesOverdue ? `${money(data.invoicesOverdue)} of it is overdue` : 'Nothing overdue',
        urgent: (data.invoicesOverdue ?? 0) > 0,
        urgentTag: 'Overdue',
        urgentTone: 'danger',
        action: 'View',
      })
    if (data.team != null)
      items.push({
        to: '/portal/team',
        icon: 'users',
        figure: String(data.team),
        text: `${noun(data.team, 'person', 'people')} on your team`,
        detail:
          data.team === 0
            ? 'No active placements yet'
            : startingSoon > 0
              ? `${workingNow} active now · ${startingSoon} starting soon`
              : `${workingNow} active now`,
        urgent: false,
        action: 'View',
      })
    if (data.openRequests != null) {
      const requestSummary =
        data.openRequests === 0
          ? 'No open requests right now'
          : data.waitingOnYou != null && data.waitingOnYou > 0
            ? withAccountTeam > 0
              ? `${withAccountTeam} with your account team · ${data.waitingOnYou} waiting on you`
              : `${data.waitingOnYou} waiting on you`
            : 'With your account team'
      items.push({
        to: '/portal/requests',
        icon: 'inbox',
        figure: String(data.openRequests),
        text: noun(data.openRequests, 'open request', 'open requests'),
        detail: requestSummary,
        urgent: false,
        action: 'View',
      })
    }
  }
  const actionItems = items
    .filter((i) => i.urgent)
    .sort((a, b) => attentionRank[a.urgentTone ?? 'info'] - attentionRank[b.urgentTone ?? 'info'])
  const overviewItems = items.filter((i) => !i.urgent)
  const pendingActionCount =
    (data?.timesheetsToApprove ?? 0) +
    (data?.waitingOnYou ?? 0) +
    (data?.candidatesToReview ?? 0) +
    (data?.invoicesDue != null && (data.invoicesOverdue ?? 0) > 0 ? 1 : 0)

  return (
    <>
      <h1 className="sr-only">Home</h1>
      <section
        aria-labelledby="portal-greeting"
        className="relative mb-6 overflow-hidden rounded-lg border border-line bg-surface p-5 sm:p-6"
      >
        <span aria-hidden="true" className="absolute inset-x-0 top-0 h-1 bg-info" />
        <div className="flex flex-wrap items-center gap-4">
          <Monogram name={clientName} tone="info" size="lg" />
          <div className="min-w-48 flex-1">
            <p className="text-label font-semibold tracking-wider text-info uppercase">Client home</p>
            <h2 id="portal-greeting" className="text-xl font-semibold">
              Welcome back, {me.displayName.split(' ')[0]}
            </h2>
            <p className="text-sm text-muted">
              {me.client?.name}: your account with {me.company.name}.
            </p>
          </div>
          <span className="inline-flex items-center gap-1.5 rounded-full border border-ok/25 bg-ok-soft px-2.5 py-1 text-xs font-medium text-ok">
            <span aria-hidden="true" className="data-mark size-1.5 rounded-full bg-ok" />
            Active account
          </span>
        </div>
      </section>

      {!data ? (
        <p className="text-sm text-muted">Loading…</p>
      ) : (
        <>
          <section aria-labelledby="portal-attention-heading" className="mb-8">
            <div className="mb-3 flex items-baseline justify-between gap-3">
              <h2 id="portal-attention-heading" className="text-base font-semibold">
                Needs your attention
              </h2>
              <p className="text-xs text-muted">
                {pendingActionCount === 0
                  ? 'Nothing is waiting on you'
                  : `${pendingActionCount} ${noun(pendingActionCount, 'item', 'items')} waiting on you`}
              </p>
            </div>
            {actionItems.length === 0 ? (
              <div className="flex items-center gap-3 rounded-lg border border-line bg-surface px-4 py-3.5 text-sm text-muted">
                <span className="inline-flex size-8 shrink-0 items-center justify-center rounded-md bg-ok-soft text-ok">
                  <Icon name="check" />
                </span>
                <span>All caught up — nothing requires your approval or reply right now.</span>
              </div>
            ) : (
              <ul aria-label="Needs your attention" className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
                {actionItems.map((item) => (
                  <li key={item.to + item.text}>
                    <AttentionCard item={item} />
                  </li>
                ))}
              </ul>
            )}
          </section>

          {overviewItems.length > 0 && (
            <section aria-labelledby="portal-overview-heading" className="mb-8">
              <div className="mb-3 flex items-baseline justify-between gap-3">
                <h2 id="portal-overview-heading" className="text-base font-semibold">
                  Account overview
                </h2>
                <p className="text-xs text-muted">Current activity across your account</p>
              </div>
              <ul aria-label="Account overview" className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
                {overviewItems.map((item) => (
                  <li key={item.to + item.text}>
                    <AttentionCard item={item} />
                  </li>
                ))}
              </ul>
            </section>
          )}

          {(data.team != null || data.openRequests != null || data.invoicesDue != null) && (
            <section aria-labelledby="portal-summary-heading">
              <h2 id="portal-summary-heading" className="mb-3 text-base font-semibold">
                Account summary
              </h2>
              <div className="grid gap-3 lg:grid-cols-2">
                {data.team != null && (
                  <SummaryCard title="Team & placements" icon="users">
                    <dl className="flex flex-col gap-2">
                      <SummaryRow label="On your team" value={String(data.team)} />
                      <SummaryRow label="Working with you now" value={String(workingNow)} />
                      <SummaryRow label="Starting soon" value={String(startingSoon)} />
                    </dl>
                    <Split
                      label="Active and starting placements"
                      parts={[
                        { value: workingNow, fill: 'bg-info', caption: `${workingNow} working` },
                        { value: startingSoon, fill: 'bg-info-secondary', caption: `${startingSoon} starting soon` },
                      ]}
                    />
                  </SummaryCard>
                )}
                {(data.openRequests != null || data.invoicesDue != null) && (
                  <SummaryCard title="Support & billing" icon="inbox">
                    {data.openRequests != null && (
                      <div className="flex flex-col gap-2.5">
                        <dl className="flex flex-col gap-2">
                          <SummaryRow label="Open requests" value={String(data.openRequests)} />
                          {data.waitingOnYou != null && (
                            <SummaryRow label="Waiting on your reply" value={String(data.waitingOnYou)} warn={data.waitingOnYou > 0} />
                          )}
                        </dl>
                        {data.waitingOnYou != null && data.openRequests > 0 && (
                          <Split
                            label="Open requests by who has the next step"
                            parts={[
                              { value: withAccountTeam, fill: 'bg-info', caption: `${withAccountTeam} with your account team` },
                              { value: data.waitingOnYou, fill: 'bg-warn', caption: `${data.waitingOnYou} waiting on you` },
                            ]}
                          />
                        )}
                      </div>
                    )}
                    {data.invoicesDue != null && (
                      <dl className={`flex flex-col gap-2 ${data.openRequests != null ? 'border-t border-line pt-3' : ''}`}>
                        <SummaryRow label="Balance due" value={money(data.invoicesDue)} />
                        {data.invoicesOverdue != null && data.invoicesOverdue > 0 && (
                          <SummaryRow label="Overdue" value={money(data.invoicesOverdue)} warn />
                        )}
                      </dl>
                    )}
                  </SummaryCard>
                )}
              </div>
            </section>
          )}
        </>
      )}
    </>
  )
}

const attentionCardTone: Record<AttentionTone, { border: string; icon: string }> = {
  danger: { border: 'border-danger/35 hover:border-danger/60 hover:bg-subtle/50', icon: 'border-danger/25 bg-danger-soft text-danger' },
  warn: { border: 'border-warn/35 hover:border-warn/60 hover:bg-subtle/50', icon: 'border-warn/25 bg-warn-soft text-warn' },
  info: { border: 'border-info/30 hover:border-info/55 hover:bg-subtle/50', icon: 'border-info/20 bg-info-soft text-info' },
  ok: { border: 'border-ok/30 hover:border-ok/55 hover:bg-subtle/50', icon: 'border-ok/20 bg-ok-soft text-ok' },
}

function AttentionCard({ item }: { item: AttentionItem }) {
  const toneStyle = item.urgent && item.urgentTone ? attentionCardTone[item.urgentTone] : null
  return (
    <Link
      to={item.to}
      className={[
        'group flex h-full items-start gap-3.5 rounded-lg border bg-surface p-4 transition-colors',
        toneStyle ? toneStyle.border : 'border-line hover:border-info/50',
      ].join(' ')}
    >
      <span
        aria-hidden="true"
        className={`inline-flex size-10 shrink-0 items-center justify-center rounded-md border ${
          toneStyle ? toneStyle.icon : 'border-line bg-subtle text-muted'
        }`}
      >
        <Icon name={item.icon} className="size-5" />
      </span>
      <span className="min-w-0 flex-1">
        <span className="inline-flex flex-wrap items-baseline gap-x-2">
          <span className="font-display text-2xl font-semibold text-ink tabular-nums" title={item.exact}>
            {item.figure}
          </span>{' '}
          <span className="text-sm font-medium text-ink">{item.text}</span>
        </span>
        {item.detail && <span className="mt-0.5 block text-xs text-muted">{item.detail}</span>}
        <span className="mt-3 flex items-center justify-between gap-2">
          {item.urgent && item.urgentTag && item.urgentTone ? <Badge tone={item.urgentTone}>{item.urgentTag}</Badge> : <span />}
          <span className="inline-flex items-center gap-1 text-xs font-medium text-info">
            {item.action}
            <Icon name="arrowRight" className="size-3.5 transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none" />
          </span>
        </span>
      </span>
    </Link>
  )
}

function SummaryCard({ title, icon, children }: { title: string; icon: IconName; children: ReactNode }) {
  return (
    <section aria-label={title} className="rounded-lg border border-line bg-surface p-5">
      <h3 className="mb-3 flex items-center gap-2 text-sm font-semibold">
        <Icon name={icon} className="size-4 text-info" />
        {title}
      </h3>
      <div className="flex flex-col gap-3 text-sm">{children}</div>
    </section>
  )
}

function SummaryRow({ label, value, warn = false }: { label: string; value: string; warn?: boolean }) {
  return (
    <div className="flex items-baseline justify-between gap-3 border-b border-line/70 pb-2 last:border-b-0 last:pb-0">
      <dt className="text-muted">{label}</dt>
      <dd className={`font-medium tabular-nums ${warn ? 'text-warn' : 'text-ink'}`}>{value}</dd>
    </div>
  )
}

/** A two-part share bar with an explicit inline legend; the rows above it state the same figures in words. */
function Split({ label, parts }: { label: string; parts: { value: number; fill: string; caption: string }[] }) {
  const total = parts.reduce((sum, p) => sum + Math.max(0, p.value), 0)
  if (total === 0) return null
  const nonZero = parts.filter((p) => p.value > 0)
  return (
    <div aria-hidden="true" title={label}>
      <div className="data-track flex h-2 gap-1 overflow-hidden rounded-full bg-surface">
        {nonZero.map((p, i) => (
          <div key={i} className={`data-mark h-full ${p.fill}`} style={{ width: `${(p.value / total) * 100}%` }} />
        ))}
      </div>
      <div className="mt-1.5 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted tabular-nums">
        {parts.map((p, i) => (
          <span key={i} className="inline-flex items-center gap-1.5">
            <span className={`data-mark size-2 shrink-0 rounded-full ${p.fill}`} />
            <span>{p.caption}</span>
          </span>
        ))}
      </div>
    </div>
  )
}
