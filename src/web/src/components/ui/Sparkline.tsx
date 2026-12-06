import { useId } from 'react'
import { smoothPath } from './chartGeometry'

/** A decorative trend line for a stat tile. The tile states the figures in words, so the line is hidden from readers. */
export function Sparkline({ values, tone = 'accent' }: { values: number[]; tone?: 'accent' | 'info' }) {
  const gradientId = `fill${useId().replace(/[^a-zA-Z0-9_-]/g, '')}`
  if (values.length < 2) return null
  const min = Math.min(...values)
  const max = Math.max(...values)
  const span = max - min || 1
  const points = values.map((v, i) => [(i / (values.length - 1)) * 100, 28 - ((v - min) / span) * 24] as [number, number])
  const line = smoothPath(points)
  const colour = tone === 'info' ? 'var(--color-info)' : 'var(--color-accent)'
  const last = points.at(-1)!

  return (
    <svg aria-hidden="true" focusable="false" viewBox="0 0 100 32" preserveAspectRatio="none" className="h-9 w-full overflow-visible">
      <defs>
        <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" style={{ stopColor: colour, stopOpacity: 0.22 }} />
          <stop offset="100%" style={{ stopColor: colour, stopOpacity: 0 }} />
        </linearGradient>
      </defs>
      <path d={`${line} L100,32 L0,32 Z`} fill={`url(#${gradientId})`} className="data-area" />
      <path
        d={line}
        fill="none"
        strokeWidth="1.75"
        strokeLinecap="round"
        strokeLinejoin="round"
        vectorEffect="non-scaling-stroke"
        className={`data-mark-line ${tone === 'info' ? 'stroke-info' : 'stroke-accent'}`}
      />
      <line
        x1={last[0]}
        y1={last[1]}
        x2={last[0]}
        y2={last[1]}
        strokeWidth="5"
        strokeLinecap="round"
        vectorEffect="non-scaling-stroke"
        className={`data-mark-line ${tone === 'info' ? 'stroke-info' : 'stroke-accent'}`}
      />
    </svg>
  )
}
