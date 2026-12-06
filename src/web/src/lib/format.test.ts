import { dateIn, formatCountry, formatMoney, formatMoneyCompact, formatShortDate, previousMonth } from './format'

test('an instant falls on the calendar date of the company time zone, not UTC', () => {
  expect(dateIn('2026-10-31T20:00:00Z', 'Asia/Manila')).toBe('2026-11-01')
  expect(dateIn('2026-11-01T03:00:00Z', 'America/New_York')).toBe('2026-10-31')
})

test('the month before a date, across a year end', () => {
  expect(previousMonth('2026-11-01')).toBe('2026-10')
  expect(previousMonth('2027-01-31')).toBe('2026-12')
})

test('currency strips redundant cents on whole amounts while keeping fractional cents', () => {
  expect(formatMoney(9250, 'USD')).toBe('$9,250')
  expect(formatMoney(109250, 'USD')).toBe('$109,250')
  expect(formatMoney(161400, 'USD')).toBe('$161,400')
  expect(formatMoney(8437.5, 'USD')).toBe('$8,437.50')
  expect(formatMoney(5043.5, 'USD')).toBe('$5,043.50')
  expect(formatMoney(0, 'USD')).toBe('$0')
})

test('compact currency drops trailing zero decimals while keeping meaningful tenths at or above 1k and uppercase M for millions', () => {
  expect(formatMoneyCompact(10000, 'USD')).toBe('$10k')
  expect(formatMoneyCompact(13900, 'USD')).toBe('$13.9k')
  expect(formatMoneyCompact(161400, 'USD')).toBe('$161.4k')
  expect(formatMoneyCompact(1000000, 'USD')).toBe('$1M')
  expect(formatMoneyCompact(1700000, 'USD')).toBe('$1.7M')
  expect(formatMoneyCompact(500, 'USD')).toBe('$500')
  expect(formatMoneyCompact(0, 'USD')).toBe('$0')
})

test('country codes format as full English region names', () => {
  expect(formatCountry('NL')).toBe('Netherlands')
  expect(formatCountry('DE')).toBe('Germany')
  expect(formatCountry('US')).toBe('United States')
  expect(formatCountry('GB')).toBe('United Kingdom')
  expect(formatCountry(null)).toBeNull()
})

test('compact date formats day and short month without year', () => {
  expect(formatShortDate('2026-11-03')).toBe('3 Nov')
  expect(formatShortDate(null)).toBe('—')
})
