import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { useCan } from '@/features/auth/permissions'
import { useMe } from '@/features/auth/session'
import { formatDate, formatMoney } from '@/lib/format'
import { billingModelLabel, contractQuery, contractStatusTone, contractTitle, type RateLine } from './api'
import { ContractDialog } from './ContractDialog'
import { AddRateDialog, EndRateDialog } from './RateLineDialogs'

export function ContractPage({ contractId }: { contractId: string }) {
  const { data: contract } = useSuspenseQuery(contractQuery(contractId))
  const { company } = useMe()
  const canManage = useCan('contracts.manage')
  const [editing, setEditing] = useState(false)
  const [adding, setAdding] = useState(false)
  const [ending, setEnding] = useState<RateLine | null>(null)

  const columns: Column<RateLine>[] = [
    {
      header: 'Role',
      cell: (l) => <span className="font-medium">{l.roleTitle}</span>,
    },
    { header: 'Billing', cell: (l) => billingModelLabel[l.billingModel] },
    {
      header: 'Rate',
      align: 'right',
      cell: (l) => formatMoney(l.rate, company.currency),
    },
    { header: 'From', cell: (l) => formatDate(l.effectiveFrom) },
    {
      header: 'To',
      cell: (l) => (l.effectiveTo ? formatDate(l.effectiveTo) : <span className="text-muted">With the contract</span>),
    },
    ...(canManage
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (l: RateLine) => (
              <Button size="sm" variant="quiet" aria-label={`End ${l.roleTitle} rate`} onPress={() => setEnding(l)}>
                End
              </Button>
            ),
          },
        ]
      : []),
  ]

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-2 text-sm text-muted">
        <Link to="/contracts" className="hover:text-ink hover:underline">
          Contracts
        </Link>
        <span aria-hidden> / </span>
        <Link to="/clients/$clientId" params={{ clientId: contract.clientId }} className="hover:text-ink hover:underline">
          {contract.clientName}
        </Link>
      </nav>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="text-xl font-semibold">{contractTitle(contract)}</h1>
        <Badge tone={contractStatusTone[contract.status]}>{contract.status}</Badge>
        {canManage && (
          <span className="ml-auto">
            <Button onPress={() => setEditing(true)}>Edit terms</Button>
          </span>
        )}
      </div>

      <section aria-labelledby="terms-heading" className="mb-6 rounded-lg border border-line bg-surface p-5">
        <h2 id="terms-heading" className="mb-3 text-sm font-semibold">
          Terms
        </h2>
        <dl className="grid grid-cols-[10rem_1fr] gap-y-2 text-sm">
          <dt className="text-muted">Client</dt>
          <dd>{contract.clientName}</dd>
          <dt className="text-muted">Runs</dt>
          <dd>
            {formatDate(contract.startDate)} to {contract.endDate ? formatDate(contract.endDate) : 'open-ended'}
          </dd>
          <dt className="text-muted">Payment terms</dt>
          <dd>{contract.paymentTermsDays} days</dd>
          <dt className="text-muted">Renewal</dt>
          <dd>{contract.autoRenew ? `Automatic, ${contract.renewalTermMonths} months at a time` : 'Manual'}</dd>
        </dl>
      </section>

      <section aria-labelledby="rates-heading">
        <div className="mb-3 flex items-center justify-between">
          <h2 id="rates-heading" className="text-sm font-semibold">
            Rate card
          </h2>
          {canManage && (
            <Button size="sm" onPress={() => setAdding(true)}>
              Add rate
            </Button>
          )}
        </div>
        <DataTable label="Rate card" columns={columns} rows={contract.rateLines} rowKey={(l) => l.id} empty="No rates yet." />
      </section>

      {editing && <ContractDialog contract={contract} onClose={() => setEditing(false)} />}
      {adding && <AddRateDialog contractId={contract.id} onClose={() => setAdding(false)} />}
      {ending && <EndRateDialog contractId={contract.id} line={ending} onClose={() => setEnding(null)} />}
    </>
  )
}
