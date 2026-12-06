import { Badge } from '@/components/ui/Badge'
import { Icon } from '@/components/ui/Icons'
import type { SlaView } from './api'

const tone = { OnTrack: 'neutral', AtRisk: 'warn', Breached: 'danger', Met: 'ok', Missed: 'danger' } as const

const wording = { OnTrack: 'on track', AtRisk: 'at risk', Breached: 'breached', Met: 'met', Missed: 'missed' } as const

const fill = { OnTrack: 'bg-accent', AtRisk: 'bg-warn', Breached: 'bg-danger', Met: 'bg-ok', Missed: 'bg-danger' } as const

/** Hours as the clock reads them: "36m" under an hour, otherwise "3.4h". */
const span = (hours: number) => (hours < 1 ? `${Math.round(hours * 60)}m` : `${Number(hours.toFixed(1))}h`)

/** The clock in words, such as "3.4h / 4h · 36m left". */
function readout(sla: SlaView, paused = false) {
  const used = `${span(sla.elapsedHours)} / ${span(sla.targetHours)}`
  if (paused) return used
  switch (sla.state) {
    case 'Met':
      return `Met in ${span(sla.elapsedHours)} of ${span(sla.targetHours)}`
    case 'Missed':
      return `${used} · missed`
    case 'Breached':
      return `${used} · ${span(sla.elapsedHours - sla.targetHours)} over`
    default:
      return `${used} · ${span(Math.max(0, sla.targetHours - sla.elapsedHours))} left`
  }
}

/** One target's state in words, such as "Response at risk". */
export function SlaBadge({ label, sla }: { label: string; sla: SlaView }) {
  return <Badge tone={tone[sla.state]}>{`${label} ${wording[sla.state]}`}</Badge>
}

/**
 * The SLA clock as a bar: how much of the target is used, coloured by state, hatched while paused (waiting on the
 * client). The readout beside it says the same in words, so the bar is decorative.
 */
function SlaMeter({ sla, paused, compact = false }: { sla: SlaView; paused: boolean; compact?: boolean }) {
  const used = sla.targetHours > 0 ? Math.min(1, sla.elapsedHours / sla.targetHours) : 1
  const showPausedSplit = paused && used > 0 && used < 1
  const overTarget = (sla.state === 'Breached' || sla.state === 'Missed') && sla.targetHours > 0 && sla.elapsedHours > sla.targetHours
  return (
    <span className={`flex flex-col ${compact ? 'min-w-36 gap-0.5' : 'min-w-44 gap-1'}`}>
      <span
        aria-hidden="true"
        className={`data-track relative block h-2 overflow-hidden rounded-full border border-line-strong bg-track ${compact ? 'w-36 max-w-full' : ''} ${paused ? 'sla-paused' : ''}`}
      >
        <span
          className={`data-mark absolute inset-y-0 left-0 block ${fill[sla.state]} ${showPausedSplit ? 'rounded-l-full border-r-2 border-surface' : 'rounded-full'}`}
          style={{ width: `${Math.max(used * 100, sla.elapsedHours > 0 ? 4 : 0)}%` }}
        />
        {overTarget && (
          <span
            aria-hidden="true"
            className="absolute inset-y-0 w-0.5 bg-surface"
            style={{ left: `${Math.min(92, Math.max(12, (sla.targetHours / sla.elapsedHours) * 100))}%` }}
          />
        )}
      </span>
      <span className={`flex items-center gap-1 font-mono whitespace-nowrap text-muted tabular-nums ${compact ? 'text-label' : 'text-xs'}`}>
        {paused && <Icon name="pause" className="size-3 shrink-0" />}
        {readout(sla, paused)}
        {paused && <span className="font-sans">· paused</span>}
      </span>
    </span>
  )
}

/** The target that needs attention now: the first response until it is answered, then the resolution. */
export function UrgentSla({ firstResponse, resolution, paused = false }: { firstResponse: SlaView; resolution: SlaView; paused?: boolean }) {
  const answered = firstResponse.state === 'Met' || firstResponse.state === 'Missed'
  const sla = answered ? resolution : firstResponse
  const running = sla.state !== 'Met' && sla.state !== 'Missed'
  return (
    <span className="flex flex-col items-start gap-1">
      <SlaBadge label={answered ? 'Resolution' : 'Response'} sla={sla} />
      <SlaMeter sla={sla} paused={paused && running} compact />
    </span>
  )
}

/** One target in full: its name, state, the clock bar and the time used against it. */
export function SlaDetail({ label, sla, paused = false }: { label: string; sla: SlaView; paused?: boolean }) {
  const running = sla.state !== 'Met' && sla.state !== 'Missed'
  return (
    <div className="flex min-w-0 flex-col gap-1.5">
      <span className="text-xs text-muted">{label}</span>
      <span>
        <SlaBadge label={label} sla={sla} />
      </span>
      <SlaMeter sla={sla} paused={paused && running} />
    </div>
  )
}
