import { useId, useState, type KeyboardEvent, type PointerEvent } from 'react'
import { niceTicks, smoothPath } from './chartGeometry'
import { TrendPill } from './TrendPill'

export interface Bar {
  label: string
  value: number
}

interface BarChartProps {
  title: string
  bars: Bar[]
  /** The exact figure, as the readout, the tooltip and the screen-reader table show it. */
  format: (value: number) => string
  /** A shorter figure for the y-axis ticks; defaults to `format`. */
  axisFormat?: (value: number) => string
  /** `area` draws a smoothed line over a soft fill (a level over time); `bar` draws columns from zero (amounts per month). */
  variant?: 'area' | 'bar'
  /** One line under the title saying what the chart measures. */
  caption?: string
}

/**
 * A twelve-month chart. The picture carries a one-line summary for screen readers and the exact figures sit in a
 * table only screen readers read, so nothing depends on seeing it. Pointer users hover a month for its value;
 * keyboard users focus the chart and step through months with the arrow keys.
 */
export function BarChart({ title, bars, format, axisFormat = format, variant = 'bar', caption }: BarChartProps) {
  const gradientId = `fill${useId().replace(/[^a-zA-Z0-9_-]/g, '')}`
  const [active, setActive] = useState<number | null>(null)
  const count = bars.length
  const first = bars[0]
  const last = bars.at(-1)
  const summary =
    first && last ? `${title}: from ${format(first.value)} in ${first.label} to ${format(last.value)} in ${last.label}` : title

  const values = bars.map((b) => b.value)
  const dataMax = Math.max(...values, 0)
  const dataMin = Math.min(...values, 0)
  // Both variants start from zero so visual proportions stay faithful to the underlying numbers.
  const ticks = niceTicks(0, Math.max(dataMax, 1), 4)
  const low = Math.min(0, dataMin)
  const high = ticks.at(-1)!
  const yOf = (value: number) => 100 - ((value - low) / (high - low || 1)) * 100
  const xOf = (index: number) => ((index + 0.5) / Math.max(count, 1)) * 100

  const shown = active ?? count - 1
  const shownBar = bars[shown]
  const firstValue = first?.value ?? 0
  const change = first && last && firstValue !== 0 ? ((last.value - firstValue) / Math.abs(firstValue)) * 100 : null

  const points = bars.map((b, i) => [xOf(i), yOf(b.value)] as [number, number])
  const line = smoothPath(points)
  const area = points.length > 1 ? `${line} L${points.at(-1)![0]},100 L${points[0]![0]},100 Z` : ''

  const onPointerMove = (event: PointerEvent<HTMLDivElement>) => {
    const rect = event.currentTarget.getBoundingClientRect()
    if (rect.width === 0 || count === 0) return
    const index = Math.floor(((event.clientX - rect.left) / rect.width) * count)
    setActive(Math.min(count - 1, Math.max(0, index)))
  }

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    const current = active ?? count - 1
    const next =
      event.key === 'ArrowLeft' || event.key === 'ArrowDown'
        ? current - 1
        : event.key === 'ArrowRight' || event.key === 'ArrowUp'
          ? current + 1
          : event.key === 'Home'
            ? 0
            : event.key === 'End'
              ? count - 1
              : null
    if (next == null) return
    event.preventDefault()
    setActive(Math.min(count - 1, Math.max(0, next)))
  }

  const tooltipAlign = shown === 0 ? 'translate-x-0' : shown === count - 1 ? '-translate-x-full' : '-translate-x-1/2'

  return (
    <figure className="flex flex-1 flex-col">
      <figcaption className="mb-3 flex flex-wrap items-end justify-between gap-x-3 gap-y-1">
        <span className="min-w-0">
          <span className="block text-xs font-medium text-muted">{title}</span>
          {caption && <span className="block text-xs text-muted">{caption}</span>}
        </span>
        <span className="flex items-center gap-2">
          {shownBar && (
            <span className="text-xs text-muted tabular-nums">
              <span className="font-semibold text-ink">{format(shownBar.value)}</span> · {shownBar.label}
            </span>
          )}
          <TrendPill percent={change} context={first ? `since ${first.label}` : undefined} />
        </span>
      </figcaption>

      <div className="flex min-h-40 flex-1 gap-2">
        <div aria-hidden="true" className="relative w-14 shrink-0 font-mono text-xs text-muted tabular-nums">
          {ticks.map((tick) => (
            <span key={tick} className="absolute right-0 -translate-y-1/2 whitespace-nowrap" style={{ top: `${yOf(tick)}%` }}>
              {axisFormat(tick)}
            </span>
          ))}
        </div>

        <div className="relative min-w-0 flex-1">
          <div role="img" aria-label={summary} className="absolute inset-0">
            {ticks.map((tick) => (
              <div
                key={tick}
                className={`absolute inset-x-0 border-t ${tick === low ? 'border-line-strong/60' : 'border-dashed border-line'}`}
                style={{ top: `${yOf(tick)}%` }}
              />
            ))}

            {variant === 'area' ? (
              <>
                <svg viewBox="0 0 100 100" preserveAspectRatio="none" className="absolute inset-0 size-full overflow-visible">
                  <defs>
                    <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
                      <stop offset="0%" style={{ stopColor: 'var(--color-accent)', stopOpacity: 0.24 }} />
                      <stop offset="100%" style={{ stopColor: 'var(--color-accent)', stopOpacity: 0.02 }} />
                    </linearGradient>
                  </defs>
                  <path d={area} fill={`url(#${gradientId})`} className="data-area" />
                  <path
                    d={line}
                    fill="none"
                    strokeWidth="2"
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    vectorEffect="non-scaling-stroke"
                    className="data-mark-line stroke-accent"
                  />
                </svg>
                {active != null && (
                  <div className="absolute inset-y-0 w-px bg-line-strong/70" style={{ left: `${xOf(shown)}%` }} />
                )}
                {shownBar && (
                  <div
                    data-active=""
                    className="data-mark absolute size-2.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-accent ring-2 ring-surface"
                    style={{ left: `${xOf(shown)}%`, top: `${yOf(shownBar.value)}%` }}
                  />
                )}
              </>
            ) : (
              <>
                <div className="absolute inset-0 flex items-end gap-1.5">
                  {bars.map((bar, i) => {
                    const emphasised = i === shown
                    return (
                      <div key={bar.label} className="flex h-full flex-1 items-end justify-center">
                        <div
                          data-active={emphasised ? '' : undefined}
                          className={`data-mark w-full max-w-8 rounded-t-sm transition-colors ${emphasised ? 'bg-accent' : 'bg-chart-bar'}`}
                          style={{ height: `${Math.max(100 - yOf(bar.value), bar.value > 0 ? 1.5 : 0)}%` }}
                        />
                      </div>
                    )
                  })}
                </div>
                {active == null && shownBar && (
                  <div
                    aria-hidden="true"
                    className="pointer-events-none absolute right-0 -translate-y-full pb-1.5"
                    style={{ top: `${yOf(shownBar.value)}%` }}
                  >
                    <span className="inline-block rounded-sm border border-accent bg-surface px-1.5 py-0.5 font-mono text-xs leading-none font-semibold whitespace-nowrap text-accent tabular-nums">
                      {axisFormat(shownBar.value)}
                    </span>
                  </div>
                )}
              </>
            )}
          </div>

          <div
            role="slider"
            tabIndex={0}
            aria-label={`${title}, month by month`}
            aria-valuemin={0}
            aria-valuemax={Math.max(count - 1, 0)}
            aria-valuenow={shown}
            aria-valuetext={shownBar ? `${shownBar.label}: ${format(shownBar.value)}` : undefined}
            onPointerMove={onPointerMove}
            onPointerLeave={() => setActive(null)}
            onKeyDown={onKeyDown}
            onBlur={() => setActive(null)}
            className="absolute inset-0 cursor-crosshair rounded-sm focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
          />

          {active != null && shownBar && (
            <div
              aria-hidden="true"
              className={`pointer-events-none absolute z-10 -translate-y-full rounded-md bg-ink px-2 py-1 text-xs whitespace-nowrap text-canvas shadow-popover ${tooltipAlign}`}
              style={{ left: `${xOf(shown)}%`, top: `calc(${yOf(shownBar.value)}% - 0.5rem)` }}
            >
              <span className="block text-xs opacity-80">{shownBar.label}</span>
              <span className="font-semibold tabular-nums">{format(shownBar.value)}</span>
            </div>
          )}
        </div>
      </div>

      <div aria-hidden="true" className="mt-1.5 ml-16 flex font-mono text-xs text-muted tabular-nums">
        {bars.map((bar, i) => (
          <span
            key={bar.label}
            className={`flex-1 text-center ${i === shown ? 'font-semibold text-accent' : ''} ${(count - 1 - i) % 2 === 1 ? 'max-sm:invisible' : ''}`}
          >
            {bar.label.slice(0, 3)}
          </span>
        ))}
      </div>

      <table aria-label={`${title} by month`} className="sr-only">
        <thead>
          <tr>
            <th scope="col">Month</th>
            <th scope="col">{title}</th>
          </tr>
        </thead>
        <tbody>
          {bars.map((bar) => (
            <tr key={bar.label}>
              <td>{bar.label}</td>
              <td>{format(bar.value)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}
