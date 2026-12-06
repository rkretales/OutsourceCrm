import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DataTable, type Column } from '@/components/ui/DataTable'
import { formatDate, formatMoney } from '@/lib/format'
import { monthLabel, type InvoiceDetail, type InvoiceLine } from './api'
import { InvoiceStatusBadge } from './InvoiceStatusBadge'

/**
 * An invoice's header, lines and totals, shared by finance and the client portal. <paramref name="onRemoveLine"/> is
 * given only where manual lines can be removed (a draft, by someone who manages invoices).
 */
export function InvoiceView({
  invoice,
  currency,
  onRemoveLine,
}: {
  invoice: InvoiceDetail
  currency: string
  onRemoveLine?: (line: InvoiceLine) => void
}) {
  const columns: Column<InvoiceLine>[] = [
    { header: 'Description', cell: (l) => l.description },
    { header: 'Quantity', align: 'right', cell: (l) => l.quantity },
    { header: 'Unit price', align: 'right', cell: (l) => formatMoney(l.unitPrice, currency) },
    { header: 'Amount', align: 'right', cell: (l) => formatMoney(l.amount, currency) },
    ...(onRemoveLine
      ? [
          {
            header: 'Actions',
            srOnlyHeader: true,
            align: 'right' as const,
            cell: (l: InvoiceLine) =>
              l.kind === 'Manual' && (
                <Button size="sm" variant="quiet" aria-label={`Remove ${l.description}`} onPress={() => onRemoveLine(l)}>
                  Remove
                </Button>
              ),
          },
        ]
      : []),
  ]

  return (
    <>
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <h1 className="font-display text-xl font-semibold tabular-nums">{invoice.number ?? `Draft for ${monthLabel(invoice.month)}`}</h1>
        <InvoiceStatusBadge status={invoice.status} isOverdue={invoice.isOverdue} />
      </div>
      {invoice.warnings.map((warning) => (
        <div key={warning} className="mb-3">
          <Alert tone="warn">{warning}</Alert>
        </div>
      ))}
      <section aria-labelledby="invoice-heading" className="mb-6 rounded-lg border border-line bg-surface p-5">
        <h2 id="invoice-heading" className="mb-3 text-sm font-semibold">
          Invoice
        </h2>
        <dl className="grid grid-cols-[10rem_1fr] gap-y-2 text-sm">
          <dt className="text-muted">Client</dt>
          <dd>{invoice.clientName}</dd>
          <dt className="text-muted">Contract</dt>
          <dd>{invoice.contractReference ?? '—'}</dd>
          <dt className="text-muted">Month billed</dt>
          <dd>{monthLabel(invoice.month)}</dd>
          {invoice.issuedOn && (
            <>
              <dt className="text-muted">Issued</dt>
              <dd>{formatDate(invoice.issuedOn)}</dd>
              <dt className="text-muted">Due</dt>
              <dd>{formatDate(invoice.dueOn)}</dd>
            </>
          )}
          {invoice.paidOn && (
            <>
              <dt className="text-muted">Paid</dt>
              <dd>{formatDate(invoice.paidOn)}</dd>
            </>
          )}
        </dl>
      </section>
      <DataTable label="Invoice lines" columns={columns} rows={invoice.lines} rowKey={(l) => l.id} empty="No lines." />
      <dl className="mt-4 ml-auto grid w-full max-w-xs grid-cols-2 gap-y-1 font-mono text-sm tabular-nums">
        <dt className="text-muted">Subtotal</dt>
        <dd className="text-right">{formatMoney(invoice.subtotal, currency)}</dd>
        <dt className="text-muted">Tax ({invoice.taxRatePercent}%)</dt>
        <dd className="text-right">{formatMoney(invoice.tax, currency)}</dd>
        <dt className="font-semibold">Total</dt>
        <dd className="text-right font-semibold">{formatMoney(invoice.total, currency)}</dd>
      </dl>
    </>
  )
}
