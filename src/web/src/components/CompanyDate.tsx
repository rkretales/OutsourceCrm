import { useMe } from '@/features/auth/session'
import { dateIn, formatDate } from '@/lib/format'

/** The date an instant falls on in the company's time zone, so "raised on" agrees with the company's own calendar. */
export function CompanyDate({ instant }: { instant: string }) {
  const { company } = useMe()
  return <>{formatDate(dateIn(instant, company.timeZoneId))}</>
}
