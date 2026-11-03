import type { ReactNode } from 'react'

const tones = {
  danger: 'border-danger/40 bg-danger-soft text-ink',
  warn: 'border-warn/40 bg-warn-soft text-ink',
  info: 'border-accent/30 bg-accent-soft text-ink',
}

/** A message the user must notice; `role="alert"` makes screen readers announce it when it appears. */
export function Alert({ tone = 'danger', children }: { tone?: keyof typeof tones; children: ReactNode }) {
  return (
    <div role="alert" className={`rounded-md border px-3 py-2 text-sm ${tones[tone]}`}>
      {children}
    </div>
  )
}
