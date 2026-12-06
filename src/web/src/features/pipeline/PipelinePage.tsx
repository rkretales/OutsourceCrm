import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { Icon, Monogram } from '@/components/ui/Icons'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatDate, formatMoney, formatMoneyCompact, formatShortDate } from '@/lib/format'
import { boardDealsQuery, dealsQuery, forecastQuery, kindLabel, openStages, stageTone, type Deal, type DealKind, type DealStage, type Forecast } from './api'
import { DealDialog } from './DealDialog'

export type PipelineView = 'board' | 'list'

interface PipelinePageProps {
  view: PipelineView
  page: number
  /** The route keeps these in the address bar; the page asks it to change them. */
  onChange: (next: { view: PipelineView; page: number }) => void
}

export function PipelinePage({ view, page, onChange }: PipelinePageProps) {
  const canManage = useCan('pipeline.manage')
  const { company } = useMe()
  const { data: forecast } = useQuery(forecastQuery)
  const [creating, setCreating] = useState(false)

  return (
    <>
      <PageHeader
        title="Pipeline"
        description="Deals with prospects and clients, worth a monthly amount. The forecast weights each deal by its stage."
        actions={
          canManage && (
            <Button variant="primary" onPress={() => setCreating(true)}>
              New deal
            </Button>
          )
        }
      />
      {forecast && <StageFunnel forecast={forecast} currency={company.currency} />}
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <SegmentedControl
          label="View"
          options={[
            { value: 'board', label: 'Board' },
            { value: 'list', label: 'List' },
          ]}
          value={view}
          onChange={(next) => onChange({ view: next as PipelineView, page: 1 })}
        />
      </div>
      {view === 'board' ? <Board /> : <DealList page={page} onPageChange={(next) => onChange({ view, page: next })} />}
      {creating && <DealDialog onClose={() => setCreating(false)} />}
    </>
  )
}

function Board() {
  const { company } = useMe()
  const { data, isPending } = useQuery(boardDealsQuery)
  const { data: forecast } = useQuery(forecastQuery)

  if (isPending) return <p className="text-sm text-muted">Loading deals…</p>
  const deals = data?.items ?? []

  return (
    <>
      {data && data.total > deals.length && (
        <p className="mb-3 text-sm text-muted">
          Showing the first {deals.length} of {data.total} open deals. Use the list for the rest.
        </p>
      )}
      <div className="grid items-start gap-4 md:grid-cols-2 xl:grid-cols-4">
        {openStages.map((stage) => {
          const inStage = deals.filter((d) => d.stage === stage)
          const totals = forecast?.stages.find((s) => s.stage === stage)
          return (
            <section
              key={stage}
              aria-labelledby={`stage-${stage}`}
              className="relative flex flex-col overflow-hidden rounded-lg border border-line bg-subtle/50 p-3"
            >
              <span aria-hidden="true" className={`data-mark absolute inset-x-0 top-0 h-0.5 ${stageAccent[stage]}`} />
              <header className="mb-3 px-1 pt-1">
                <h2 id={`stage-${stage}`} className="flex items-center gap-2 text-sm font-semibold">
                  {stage}
                  <span className="rounded-full border border-line bg-surface px-1.5 text-label font-medium text-muted tabular-nums">
                    {inStage.length}
                    <span className="sr-only"> {inStage.length === 1 ? 'deal' : 'deals'}</span>
                  </span>
                  <span className="ml-auto text-xs font-normal text-muted tabular-nums">{totals?.probabilityPercent}%</span>
                </h2>
                <p className="mt-0.5 text-xs text-muted tabular-nums">{formatMoney(totals?.weightedValue ?? 0, company.currency)} weighted</p>
              </header>
              {inStage.length === 0 ? (
                <p className="flex flex-1 flex-col items-center justify-center gap-1.5 rounded-md border border-dashed border-line-strong/50 px-3 py-8 text-center text-xs text-muted">
                  <Icon name="layers" className="size-5" />
                  No deals in {stage}
                </p>
              ) : (
                <ul aria-label={`${stage} deals`} className="flex flex-col gap-2">
                  {inStage.map((deal) => (
                    <DealCard key={deal.id} deal={deal} currency={company.currency} />
                  ))}
                </ul>
              )}
            </section>
          )
        })}
      </div>
    </>
  )
}

const stageAccent: Record<DealStage, string> = {
  Lead: 'bg-stage-lead',
  Qualified: 'bg-stage-qualified',
  Proposal: 'bg-stage-proposal',
  Negotiation: 'bg-stage-negotiation',
  Won: 'bg-ok',
  Lost: 'bg-danger',
}

/** The open pipeline as one bar: each stage's share of the monthly value, with the forecast it weights to. */
function StageFunnel({ forecast, currency }: { forecast: Forecast; currency: string }) {
  const total = forecast.monthlyTotal || 1
  return (
    <section aria-label="Stage funnel" className="mb-5 rounded-lg border border-line bg-surface p-4 sm:p-5">
      <div className="mb-3 flex flex-wrap items-end justify-between gap-x-6 gap-y-2">
        <div>
          <p className="text-xs text-muted">Open monthly value</p>
          <p className="font-display text-xl font-semibold tabular-nums">{formatMoney(forecast.monthlyTotal, currency)}</p>
        </div>
        <div className="text-right">
          <p className="text-xs text-muted">Weighted forecast</p>
          <p className="font-display text-xl font-semibold text-accent tabular-nums">
            <span>{formatMoney(forecast.weightedTotal, currency)}</span>
          </p>
        </div>
      </div>
      <div aria-hidden="true" className="data-track flex h-2.5 gap-0.5 overflow-hidden rounded-full bg-subtle">
        {forecast.stages.map((s) =>
          s.monthlyValue > 0 ? (
            <div key={s.stage} className={`data-mark h-full ${stageAccent[s.stage]}`} style={{ width: `${(s.monthlyValue / total) * 100}%` }} />
          ) : null,
        )}
      </div>
      <ul className="mt-3 grid grid-cols-2 gap-x-4 gap-y-2 text-xs sm:grid-cols-4">
        {forecast.stages.map((s) => (
          <li key={s.stage} className="flex min-w-0 items-center gap-2">
            <span aria-hidden="true" className={`data-mark size-2 shrink-0 rounded-full ${stageAccent[s.stage]}`} />
            <span className="truncate text-ink">{s.stage}</span>
            <span className="text-muted tabular-nums">{s.count}</span>
            <span className="ml-auto font-medium text-ink tabular-nums sm:ml-1.5" title={formatMoney(s.monthlyValue, currency)}>
              {formatMoneyCompact(s.monthlyValue, currency)}
            </span>
          </li>
        ))}
      </ul>
    </section>
  )
}

const kindPill: Record<DealKind, string> = {
  NewClient: 'border-info/25 bg-info-soft text-info',
  Expansion: 'border-accent/25 bg-accent-soft text-accent',
  Renewal: 'border-line bg-subtle text-muted',
}

function DealCard({ deal, currency }: { deal: Deal; currency: string }) {
  const seatRole = `${deal.seats} ${deal.seats === 1 ? 'seat' : 'seats'} · ${deal.roleTitle}`
  return (
    <li className="rounded-md border border-line bg-surface p-2.5 text-sm transition-colors hover:border-line-strong/60">
      <div className="flex items-start gap-2">
        <Monogram name={deal.clientName} size="sm" tone="info" />
        <div className="min-w-0 flex-1">
          <Link to="/deals/$dealId" params={{ dealId: deal.id }} className="block leading-snug font-medium text-ink hover:text-accent hover:underline">
            {deal.title}
          </Link>
          <p className="truncate text-xs text-muted">{deal.clientName}</p>
        </div>
      </div>
      <div className="mt-2">
        <span className={`inline-flex items-center rounded-full border px-1.5 py-px text-label font-medium whitespace-nowrap ${kindPill[deal.kind]}`}>
          {kindLabel[deal.kind]}
        </span>
        <p className="mt-1 text-xs leading-snug text-muted">{seatRole}</p>
      </div>
      <p className="mt-2 flex items-baseline justify-between gap-2">
        <span className="font-display text-base font-semibold tabular-nums">
          {formatMoney(deal.monthlyValue, currency)}
          <span className="ml-0.5 font-sans text-xs font-medium text-muted">/mo</span>
        </span>
        <span className="rounded-sm bg-subtle px-1.5 py-0.5 text-label text-muted tabular-nums">
          Weighted {formatMoneyCompact(deal.weightedValue, currency)}
        </span>
      </p>
      <div className="mt-2.5 flex items-center justify-between gap-2 border-t border-line/70 pt-2 text-xs text-muted">
        <span className="flex min-w-0 items-center gap-1.5">
          <Monogram name={deal.owner.displayName} size="sm" tone="accent" shape="circle" />
          <span className="truncate">{deal.owner.displayName}</span>
        </span>
        <span
          title={`Expected close: ${formatDate(deal.expectedCloseDate)}`}
          className="inline-flex shrink-0 items-center gap-1 whitespace-nowrap tabular-nums"
        >
          <Icon name="calendar" className="size-3" />
          <span className="sr-only">Expected close</span>
          {formatShortDate(deal.expectedCloseDate)}
        </span>
      </div>
    </li>
  )
}

function DealList({ page, onPageChange }: { page: number; onPageChange: (page: number) => void }) {
  const { company } = useMe()
  const { data, isPending } = useQuery(dealsQuery(page))
  const columns: Column<Deal>[] = [
    {
      header: 'Deal',
      cell: (d) => (
        <Link
          to="/deals/$dealId"
          params={{ dealId: d.id }}
          className="font-medium text-ink underline-offset-2 transition-colors group-hover:text-accent group-hover:underline hover:text-accent hover:underline"
        >
          {d.title}
        </Link>
      ),
    },
    { header: 'Client', cell: (d) => d.clientName },
    { header: 'Kind', cell: (d) => kindLabel[d.kind] },
    { header: 'Stage', cell: (d) => <Badge tone={stageTone[d.stage]}>{d.stage}</Badge> },
    { header: 'Monthly value', align: 'right', cell: (d) => formatMoney(d.monthlyValue, company.currency) },
    { header: 'Expected close', cell: (d) => formatDate(d.expectedCloseDate) },
    { header: 'Owner', cell: (d) => d.owner.displayName },
  ]
  return (
    <>
      <DataTable label="Deals" columns={columns} rows={data?.items} rowKey={(d) => d.id} isLoading={isPending} empty="No deals yet." />
      {data && <Pagination page={data.page} pageSize={data.pageSize} total={data.total} onChange={onPageChange} />}
    </>
  )
}
