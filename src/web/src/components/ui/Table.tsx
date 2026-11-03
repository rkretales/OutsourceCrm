import type { ReactNode, TdHTMLAttributes, ThHTMLAttributes } from 'react'

/** A plain, dense data table. Semantic HTML keeps rows and headers readable by screen readers without extra roles. */
export function Table({ label, isBusy, children }: { label: string; isBusy?: boolean; children: ReactNode }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-line bg-surface">
      <table aria-label={label} aria-busy={isBusy || undefined} className="w-full border-collapse text-sm">
        {children}
      </table>
    </div>
  )
}

export function Th({ className = '', ...props }: ThHTMLAttributes<HTMLTableCellElement>) {
  return (
    <th
      scope="col"
      {...props}
      className={`border-b border-line bg-subtle px-3 py-2 text-left text-xs font-semibold tracking-wide text-muted uppercase ${className}`}
    />
  )
}

export function Td({ className = '', ...props }: TdHTMLAttributes<HTMLTableCellElement>) {
  return <td {...props} className={`border-b border-line px-3 py-2.5 align-middle ${className}`} />
}
