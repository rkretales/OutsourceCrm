import { Badge } from '@/components/ui/Badge'
import { timesheetStatusTone, type Timesheet } from './api'

/** A timesheet's status, with the client's comment on a rejection and a note when the system approved it. */
export function TimesheetStatusCell({ timesheet }: { timesheet: Timesheet }) {
  return (
    <span className="flex flex-wrap items-center gap-1.5">
      <Badge tone={timesheetStatusTone[timesheet.status]}>{timesheet.status}</Badge>
      {timesheet.deemedApproved && <Badge tone="neutral">Deemed approved</Badge>}
      {timesheet.status === 'Rejected' && timesheet.rejectionComment && (
        <span className="text-xs text-muted">“{timesheet.rejectionComment}”</span>
      )}
    </span>
  )
}

/** Total hours, flagged when the week runs long (more than 50 hours is accepted but worth a second look). */
export function HoursCell({ timesheet }: { timesheet: Timesheet }) {
  return (
    <span className="tabular-nums">
      {timesheet.totalHours}
      {timesheet.isLongWeek && (
        <span className="ml-1.5 text-xs text-warn" title="More than 50 hours this week">
          long week
        </span>
      )}
    </span>
  )
}
