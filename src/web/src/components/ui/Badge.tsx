import type { ReactNode } from 'react'

const tones = {
  neutral: 'bg-subtle text-ink border-line',
  accent: 'bg-accent-soft text-accent border-accent/25',
  info: 'bg-info-soft text-info border-info/25',
  ok: 'bg-ok-soft text-ok border-ok/25',
  warn: 'bg-warn-soft text-warn border-warn/30',
  danger: 'bg-danger-soft text-danger border-danger/25',
}

export type BadgeTone = keyof typeof tones

function ToneMark({ tone }: { tone: BadgeTone }) {
  return (
    <svg aria-hidden="true" viewBox="0 0 8 8" className="size-2 shrink-0">
      {tone === 'ok' && <circle cx="4" cy="4" r="2.75" fill="currentColor" />}
      {tone === 'warn' && <polygon points="4,1 7.25,6.75 0.75,6.75" fill="currentColor" />}
      {tone === 'danger' && <polygon points="4,0.75 7.25,4 4,7.25 0.75,4" fill="currentColor" />}
      {tone === 'info' && <rect x="1.5" y="1.5" width="5" height="5" rx="1" fill="currentColor" />}
      {tone === 'accent' && (
        <>
          <circle cx="4" cy="4" r="3" fill="none" stroke="currentColor" strokeWidth="1.25" />
          <circle cx="4" cy="4" r="1.25" fill="currentColor" />
        </>
      )}
      {tone === 'neutral' && <circle cx="4" cy="4" r="2.25" fill="none" stroke="currentColor" strokeWidth="1.5" />}
    </svg>
  )
}

export function Badge({ tone = 'neutral', children }: { tone?: BadgeTone; children: ReactNode }) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-sm border px-1.5 py-0.5 text-xs font-medium whitespace-nowrap ${tones[tone]}`}
    >
      <ToneMark tone={tone} />
      {children}
    </span>
  )
}
