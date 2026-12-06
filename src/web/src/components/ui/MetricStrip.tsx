import type { ReactNode } from 'react'
import { Icon, type IconName } from './Icons'

export interface Metric {
  label: string
  value: ReactNode
  icon: IconName
  hint?: string
  tone?: 'default' | 'accent' | 'info' | 'warn' | 'danger'
}

const wells = {
  default: 'bg-subtle text-muted',
  accent: 'bg-accent-soft text-accent',
  info: 'bg-info-soft text-info',
  warn: 'bg-warn-soft text-warn',
  danger: 'bg-danger-soft text-danger',
}

/** A compact row of summary figures above a list, so the list's shape reads before its rows. */
export function MetricStrip({ label, metrics }: { label: string; metrics: Metric[] }) {
  return (
    <dl aria-label={label} className="mb-4 grid grid-cols-1 gap-3 sm:grid-cols-3">
      {metrics.map((m) => (
        <div key={m.label} className="flex min-w-0 items-center gap-3 rounded-lg border border-line bg-surface px-3.5 py-2.5">
          <span aria-hidden="true" className={`inline-flex size-8 shrink-0 items-center justify-center rounded-md ${wells[m.tone ?? 'default']}`}>
            <Icon name={m.icon} className="size-4" />
          </span>
          <div className="min-w-0 flex-1">
            <dt className="truncate text-xs font-medium text-muted">{m.label}</dt>
            <dd className="mt-0.5 flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
              <span className="font-display text-lg leading-tight font-semibold text-ink tabular-nums">{m.value}</span>
              {m.hint && <span className="truncate text-xs text-muted">{m.hint}</span>}
            </dd>
          </div>
        </div>
      ))}
    </dl>
  )
}
