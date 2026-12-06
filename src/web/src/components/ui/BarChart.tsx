export interface Bar {
  label: string
  value: number
}

/**
 * A plain bar chart for a short series (twelve months). The picture carries a one-line summary for screen readers,
 * and the exact figures sit in a table only screen readers read, so nothing depends on seeing the bars.
 */
export function BarChart({ title, bars, format }: { title: string; bars: Bar[]; format: (value: number) => string }) {
  const max = Math.max(...bars.map((b) => b.value), 1)
  const first = bars[0]
  const last = bars.at(-1)
  const summary =
    first && last ? `${title}: from ${format(first.value)} in ${first.label} to ${format(last.value)} in ${last.label}` : title

  return (
    <figure className="flex flex-col gap-2">
      <div role="img" aria-label={summary} className="flex h-32 items-end gap-1.5 border-b border-line pb-1">
        {bars.map((bar) => (
          <div key={bar.label} className="flex h-full flex-1 flex-col justify-end">
            <div className="rounded-t-sm bg-accent/85" style={{ height: `${Math.max((bar.value / max) * 100, bar.value > 0 ? 2 : 0)}%` }} />
          </div>
        ))}
      </div>
      <div aria-hidden="true" className="flex gap-1.5 font-mono text-label text-muted tabular-nums">
        {bars.map((bar) => (
          <span key={bar.label} className="flex-1 text-center">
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
