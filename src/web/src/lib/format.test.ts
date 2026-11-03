import { dateIn, previousMonth } from './format'

test('an instant falls on the calendar date of the company time zone, not UTC', () => {
  expect(dateIn('2026-10-31T20:00:00Z', 'Asia/Manila')).toBe('2026-11-01')
  expect(dateIn('2026-11-01T03:00:00Z', 'America/New_York')).toBe('2026-10-31')
})

test('the month before a date, across a year end', () => {
  expect(previousMonth('2026-11-01')).toBe('2026-10')
  expect(previousMonth('2027-01-31')).toBe('2026-12')
})
