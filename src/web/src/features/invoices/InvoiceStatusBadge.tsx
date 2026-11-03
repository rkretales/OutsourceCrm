import { Badge } from '@/components/ui/Badge'
import { invoiceStatusTone, type InvoiceStatus } from './api'

export function InvoiceStatusBadge({ status, isOverdue }: { status: InvoiceStatus; isOverdue: boolean }) {
  return (
    <span className="flex flex-wrap items-center gap-1.5">
      <Badge tone={invoiceStatusTone[status]}>{status}</Badge>
      {isOverdue && <Badge tone="danger">Overdue</Badge>}
    </span>
  )
}
