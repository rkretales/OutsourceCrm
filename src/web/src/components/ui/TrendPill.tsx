import { Icon } from './Icons'

/**
 * A signed change as a small pill: green and rising, red and falling, neutral when flat. The sign is always written
 * out, so the direction never rests on colour or the arrow alone.
 */
export function TrendPill({ percent, context, invert = false }: { percent: number | null; context?: string; invert?: boolean }) {
  if (percent == null || !Number.isFinite(percent)) return null
  const rounded = Math.round(percent * 10) / 10
  const direction = rounded > 0 ? 'up' : rounded < 0 ? 'down' : 'flat'
  const good = invert ? direction === 'down' : direction === 'up'
  const tone =
    direction === 'flat' ? 'bg-subtle text-muted border-line' : good ? 'bg-ok-soft text-ok border-ok/25' : 'bg-danger-soft text-danger border-danger/25'
  const text = `${rounded > 0 ? '+' : rounded < 0 ? '−' : '±'}${Math.abs(rounded).toFixed(1)}%`

  return (
    <span className={`inline-flex items-center gap-0.5 rounded-full border px-1.5 py-px text-xs font-medium whitespace-nowrap tabular-nums ${tone}`}>
      {direction !== 'flat' && <Icon name={direction === 'up' ? 'arrowUpRight' : 'arrowDownRight'} className="size-3" />}
      {text}
      {context && <span className="sr-only"> {context}</span>}
    </span>
  )
}
