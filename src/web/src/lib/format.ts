/** A calendar date as the API sends and receives it, and as a date input's value: yyyy-mm-dd. */
export const isoDatePattern = /^\d{4}-\d{2}-\d{2}$/

const dateFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })

/** A calendar date from the API ("2027-12-31") as "31 Dec 2027": unambiguous whatever the reader's locale. */
export const formatDate = (isoDate: string | null | undefined) => (isoDate ? dateFormat.format(new Date(`${isoDate}T00:00:00Z`)) : '—')

/** An amount in the company's currency (ADR 0005: one currency per company). */
export const formatMoney = (amount: number, currency: string) =>
  new Intl.NumberFormat(undefined, { style: 'currency', currency, currencyDisplay: 'narrowSymbol' }).format(amount)

/** The calendar date (yyyy-mm-dd) an instant falls on in a time zone: the company's, for dates the business reasons in. */
export const dateIn = (instant: string | Date, timeZone: string) =>
  new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(instant))

/** The month (yyyy-mm) before a calendar date. */
export const previousMonth = (isoDate: string) => {
  const year = Number(isoDate.slice(0, 4))
  const month = Number(isoDate.slice(5, 7))
  return new Date(Date.UTC(year, month - 2, 1)).toISOString().slice(0, 7)
}
