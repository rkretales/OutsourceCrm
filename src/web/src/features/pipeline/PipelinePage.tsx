import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatDate, formatMoney } from '@/lib/format'
import { boardDealsQuery, dealsQuery, forecastQuery, kindLabel, openStages, stageProbability, stageTone, type Deal } from './api'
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
        {forecast && (
          <p className="text-sm text-muted">
            Weighted forecast{' '}
            <span className="ml-1 font-semibold text-ink tabular-nums">{formatMoney(forecast.weightedTotal, company.currency)}</span>
            <span className="ml-1">a month</span>
          </p>
        )}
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
      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        {openStages.map((stage) => {
          const inStage = deals.filter((d) => d.stage === stage)
          const weighted = forecast?.stages.find((s) => s.stage === stage)?.weightedValue ?? 0
          return (
            <section
              key={stage}
              aria-labelledby={`stage-${stage}`}
              className="flex flex-col rounded-lg border border-line bg-subtle/50 p-3"
            >
              <header className="mb-3">
                <h2 id={`stage-${stage}`} className="flex items-baseline justify-between text-sm font-semibold">
                  {stage}
                  <span className="text-xs font-normal text-muted">{stageProbability[stage]}%</span>
                </h2>
                <p className="text-xs text-muted tabular-nums">{formatMoney(weighted, company.currency)} weighted</p>
              </header>
              {inStage.length === 0 ? (
                <p className="text-xs text-muted">No deals.</p>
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

function DealCard({ deal, currency }: { deal: Deal; currency: string }) {
  return (
    <li className="rounded-md border border-line bg-surface p-3 text-sm shadow-xs">
      <Link to="/deals/$dealId" params={{ dealId: deal.id }} className="font-medium hover:text-accent hover:underline">
        {deal.title}
      </Link>
      <p className="text-xs text-muted">{deal.clientName}</p>
      <p className="mt-2 flex items-center justify-between gap-2 text-xs">
        <span className="tabular-nums">{formatMoney(deal.monthlyValue, currency)} / month</span>
        <span className="text-muted">{formatDate(deal.expectedCloseDate)}</span>
      </p>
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
        <Link to="/deals/$dealId" params={{ dealId: d.id }} className="font-medium text-ink hover:text-accent hover:underline">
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
