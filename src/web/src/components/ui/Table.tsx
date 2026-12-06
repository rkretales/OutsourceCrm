import type { ReactNode, TdHTMLAttributes, ThHTMLAttributes } from 'react'

/** A plain, dense data table. Semantic HTML keeps rows and headers readable by screen readers without extra roles. */
export function Table({ label, isBusy, footer, children }: { label: string; isBusy?: boolean; footer?: ReactNode; children: ReactNode }) {
  return (
    <div className="overflow-hidden rounded-lg border border-line bg-surface">
      <div className="overflow-x-auto">
        <table aria-label={label} aria-busy={isBusy || undefined} className="w-full border-collapse text-sm">
          {children}
        </table>
      </div>
      {footer && <div className="border-t border-line bg-subtle/40 px-4 py-2.5 text-xs text-muted">{footer}</div>}
    </div>
  )
}

const hasHorizontalPadding = (className: string) => /\bpx-/.test(className)

export function Th({ className = '', ...props }: ThHTMLAttributes<HTMLTableCellElement>) {
  return (
    <th
      scope="col"
      {...props}
      className={`border-b border-line bg-subtle/70 ${hasHorizontalPadding(className) ? '' : 'px-4'} py-2.5 text-left text-label font-semibold tracking-wider whitespace-nowrap text-muted uppercase ${className}`}
    />
  )
}

export function Td({ className = '', ...props }: TdHTMLAttributes<HTMLTableCellElement>) {
  return (
    <td
      {...props}
      className={`border-b border-line ${hasHorizontalPadding(className) ? '' : 'px-4'} py-3 align-middle ${className}`}
    />
  )
}
