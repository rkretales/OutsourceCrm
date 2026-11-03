import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Select } from '@/components/ui/Select'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatDate, formatMoney } from '@/lib/format'
import { dealQuery, kindLabel, openStages, stageProbability, stageTone, useMoveDealStage, useWinDeal } from './api'
import { DealOutcomes, WinOutcomeMessage } from './DealOutcomes'

export function DealPage({ dealId }: { dealId: string }) {
  const { data: deal } = useSuspenseQuery(dealQuery(dealId))
  const { company } = useMe()
  const canManage = useCan('pipeline.manage')
  const move = useMoveDealStage(deal.id)
  const win = useWinDeal(deal.id)
  const isOpen = deal.stage !== 'Won' && deal.stage !== 'Lost'

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/pipeline" className="hover:text-ink hover:underline">
          Pipeline
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{deal.title}</h1>
        <Badge tone={stageTone[deal.stage]}>{deal.stage}</Badge>
      </div>

      {win.data && <WinOutcomeMessage outcome={win.data} />}
      <div className="grid gap-6 lg:grid-cols-3">
        <section aria-labelledby="deal-heading" className="rounded-lg border border-line bg-surface p-5 lg:col-span-2">
          <h2 id="deal-heading" className="mb-3 text-sm font-semibold">
            Deal
          </h2>
          <dl className="grid grid-cols-[10rem_1fr] gap-y-2 text-sm">
            <dt className="text-muted">Client</dt>
            <dd>
              <Link to="/clients/$clientId" params={{ clientId: deal.clientId }} className="text-accent underline">
                {deal.clientName}
              </Link>
            </dd>
            <dt className="text-muted">Kind</dt>
            <dd>{kindLabel[deal.kind]}</dd>
            <dt className="text-muted">Seats</dt>
            <dd>
              {deal.seats} × {deal.roleTitle} at {formatMoney(deal.monthlyRate, company.currency)}
            </dd>
            <dt className="text-muted">Value</dt>
            <dd className="font-medium tabular-nums">{formatMoney(deal.monthlyValue, company.currency)} a month</dd>
            <dt className="text-muted">Expected close</dt>
            <dd>{formatDate(deal.expectedCloseDate)}</dd>
            <dt className="text-muted">Owner</dt>
            <dd>{deal.owner.displayName}</dd>
            {deal.closedOn && (
              <>
                <dt className="text-muted">Closed</dt>
                <dd>{formatDate(deal.closedOn)}</dd>
              </>
            )}
            {deal.lostReason && (
              <>
                <dt className="text-muted">Lost because</dt>
                <dd>{deal.lostReason}</dd>
              </>
            )}
          </dl>
        </section>

        {isOpen && (
          <section aria-labelledby="progress-heading" className="rounded-lg border border-line bg-surface p-5">
            <h2 id="progress-heading" className="mb-3 text-sm font-semibold">
              Progress
            </h2>
            {move.error && <Alert>{move.error.message}</Alert>}
            {canManage ? (
              <Select
                label="Stage"
                value={deal.stage}
                onChange={(stage) => stage !== deal.stage && move.mutate(stage as (typeof openStages)[number])}
                options={openStages.map((s) => ({ value: s, label: s }))}
              />
            ) : (
              <p className="text-sm">{deal.stage}</p>
            )}
            <p className="mt-3 text-xs text-muted">
              Counts {stageProbability[deal.stage as (typeof openStages)[number]]}% of its value towards the forecast:{' '}
              {formatMoney(deal.weightedValue, company.currency)} a month.
            </p>
            {canManage && <DealOutcomes deal={deal} win={win} />}
          </section>
        )}
      </div>
    </>
  )
}
