import { Badge } from '@/components/ui/Badge'
import type { SlaView } from './api'

const tone = { OnTrack: 'neutral', AtRisk: 'warn', Breached: 'danger', Met: 'ok', Missed: 'danger' } as const

const wording = { OnTrack: 'on track', AtRisk: 'at risk', Breached: 'breached', Met: 'met', Missed: 'missed' } as const

/** One target's state in words, such as "Response at risk". */
export function SlaBadge({ label, sla }: { label: string; sla: SlaView }) {
  return <Badge tone={tone[sla.state]}>{`${label} ${wording[sla.state]}`}</Badge>
}

/** The target that needs attention now: the first response until it is answered, then the resolution. */
export function UrgentSla({ firstResponse, resolution }: { firstResponse: SlaView; resolution: SlaView }) {
  const answered = firstResponse.state === 'Met' || firstResponse.state === 'Missed'
  return answered ? <SlaBadge label="Resolution" sla={resolution} /> : <SlaBadge label="Response" sla={firstResponse} />
}

/** Hours counted against the target, in words. */
export function SlaDetail({ label, sla }: { label: string; sla: SlaView }) {
  return (
    <div className="flex flex-col gap-1">
      <span className="text-xs text-muted">{label}</span>
      <SlaBadge label={label} sla={sla} />
      <span className="font-mono text-xs text-muted tabular-nums">
        {sla.elapsedHours} of {sla.targetHours} hours
      </span>
    </div>
  )
}
