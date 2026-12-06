/** A calendar date as the API sends and receives it, and as a date input's value: yyyy-mm-dd. */
export const isoDatePattern = /^\d{4}-\d{2}-\d{2}$/

const dateFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })
const shortDateFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', timeZone: 'UTC' })
const regionNames = new Intl.DisplayNames(['en'], { type: 'region' })

/** A 2-letter ISO 3166-1 country code ("NL", "GB") as its English name ("Netherlands", "United Kingdom"). */
export const formatCountry = (code: string | null | undefined) => {
  if (!code) return null
  const trimmed = code.trim()
  if (!trimmed) return null
  if (!/^[a-zA-Z]{2}$/.test(trimmed)) return trimmed
  try {
    return regionNames.of(trimmed.toUpperCase()) ?? trimmed
  } catch {
    return trimmed
  }
}

/** A calendar date from the API ("2027-12-31") as "31 Dec 2027": unambiguous whatever the reader's locale. */
export const formatDate = (isoDate: string | null | undefined) => (isoDate ? dateFormat.format(new Date(`${isoDate}T00:00:00Z`)) : '—')

/** A compact calendar date ("3 Nov") for dense table cells; pair with `formatDate` in a `title` attribute. */
export const formatShortDate = (isoDate: string | null | undefined) =>
  isoDate ? shortDateFormat.format(new Date(`${isoDate}T00:00:00Z`)) : '—'

/** An amount in the company's currency (ADR 0005: one currency per company), dropping redundant `.00` on whole amounts. */
export const formatMoney = (amount: number, currency: string) => {
  const whole = Math.round(Math.abs(amount) * 100) % 100 === 0
  return new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency,
    currencyDisplay: 'narrowSymbol',
    ...(whole ? { minimumFractionDigits: 0, maximumFractionDigits: 0 } : {}),
  }).format(amount)
}

/** A headline amount, shortened for a tile or axis: 161400 as "$161.4k", 10000 as "$10k", 1700000 as "$1.7M". Pair it with the exact figure in a title. */
export const formatMoneyCompact = (amount: number, currency: string) => {
  const maxDigits = Math.abs(amount) >= 1000 ? 1 : 0
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency,
    currencyDisplay: 'narrowSymbol',
    notation: 'compact',
    minimumFractionDigits: 0,
    maximumFractionDigits: maxDigits,
  })
    .format(amount)
    .replace(/K$/, 'k')
}

/** The relative change from the first to the last value of a series, as a percentage; null when it cannot be said. */
export const percentChange = (series: number[]) => {
  const first = series[0]
  const last = series.at(-1)
  if (first == null || last == null || first === 0 || series.length < 2) return null
  return ((last - first) / Math.abs(first)) * 100
}

/** The calendar date (yyyy-mm-dd) an instant falls on in a time zone: the company's, for dates the business reasons in. */
export const dateIn = (instant: string | Date, timeZone: string) =>
  new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(instant))

/** The month (yyyy-mm) before a calendar date. */
export const previousMonth = (isoDate: string) => {
  const year = Number(isoDate.slice(0, 4))
  const month = Number(isoDate.slice(5, 7))
  return new Date(Date.UTC(year, month - 2, 1)).toISOString().slice(0, 7)
}
