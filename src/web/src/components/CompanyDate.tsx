import { useMe } from '@/features/auth/session'
import { dateIn, formatDate, formatShortDate } from '@/lib/format'

/** The date an instant falls on in the company's time zone, so "raised on" agrees with the company's own calendar. */
export function CompanyDate({ instant, compact = false }: { instant: string; compact?: boolean }) {
  const { company } = useMe()
  const iso = dateIn(instant, company.timeZoneId)
  const full = formatDate(iso)
  if (!compact) return <>{full}</>
  return (
    <time dateTime={iso} title={full} className="whitespace-nowrap tabular-nums">
      {formatShortDate(iso)}
    </time>
  )
}
