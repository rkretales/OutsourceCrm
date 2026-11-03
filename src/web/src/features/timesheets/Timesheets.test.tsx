import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const timesheet = (overrides: Record<string, unknown>) => ({
  id: 't1',
  deploymentId: 'd1',
  staffName: 'Maya Lindqvist',
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  roleTitle: 'QA Analyst',
  weekStart: '2026-11-02',
  hours: [8, 8, 8, 8, 8, 0, 0],
  totalHours: 40,
  isLongWeek: false,
  status: 'Draft',
  submittedAt: null,
  decidedAt: null,
  rejectionComment: null,
  deemedApproved: false,
  ...overrides,
})

const timesheets = [
  timesheet({}),
  timesheet({ id: 't2', weekStart: '2026-10-26', status: 'Approved', deemedApproved: true, submittedAt: '2026-11-01T10:00:00Z' }),
  timesheet({ id: 't3', weekStart: '2026-10-19', status: 'Rejected', rejectionComment: 'Wednesday was a holiday' }),
]

function timesheetsApi(me = signedInAs({ permissions: ['timesheets.view', 'timesheets.manage'] })) {
  const sent: { url: string; body: unknown }[] = []
  const record = async (request: Request, response: Response) => {
    sent.push({ url: new URL(request.url).pathname, body: await request.json().catch(() => null) })
    return response
  }
  server.use(
    http.get('/api/me', () => HttpResponse.json(me)),
    http.get('/api/timesheets', () => HttpResponse.json({ items: timesheets, page: 1, pageSize: 25, total: 3 })),
    http.get('/api/deployments', ({ request }) => {
      const model = new URL(request.url).searchParams.get('billingModel')
      return HttpResponse.json({
        items: [
          {
            id: 'd1',
            staffMemberId: 's1',
            staffName: 'Maya Lindqvist',
            clientId: 'c2',
            clientName: 'Brightwater Logistics',
            roleTitle: 'QA Analyst',
            billingModel: 'Hourly',
            startDate: '2026-01-05',
            endDate: null,
            status: 'Active',
            endReason: null,
          },
          {
            id: 'd2',
            staffMemberId: 's2',
            staffName: 'Jonah Reyes',
            clientId: 'c2',
            clientName: 'Brightwater Logistics',
            roleTitle: 'Team Lead',
            billingModel: 'PerSeatMonthly',
            startDate: '2026-01-05',
            endDate: null,
            status: 'Active',
            endReason: null,
          },
        ].filter((d) => !model || d.billingModel === model),
        page: 1,
        pageSize: 100,
        total: 2,
      })
    }),
    http.post('/api/timesheets', ({ request }) => record(request, HttpResponse.json({ id: 't9' }, { status: 201 }))),
    http.post('/api/timesheets/:id/submit', ({ request }) => record(request, new HttpResponse(null, { status: 204 }))),
    http.get('/api/portal/timesheets', () =>
      HttpResponse.json({
        items: [timesheet({ status: 'Submitted', submittedAt: '2026-11-08T09:00:00Z' })],
        page: 1,
        pageSize: 25,
        total: 1,
      }),
    ),
    http.post('/api/portal/timesheets/:id/:decision', ({ request }) => record(request, new HttpResponse(null, { status: 204 }))),
  )
  return { sent }
}

test('timesheets show the week, hours and status, and mark deemed approvals and rejections', async () => {
  timesheetsApi()

  render(<App initialPath="/timesheets" />)

  const draft = await screen.findByRole('row', { name: /2 Nov 2026/ })
  expect(within(draft).getByText('40')).toBeInTheDocument()
  expect(within(screen.getByRole('row', { name: /26 Oct 2026/ })).getByText('Deemed approved')).toBeInTheDocument()
  expect(within(screen.getByRole('row', { name: /19 Oct 2026/ })).getByText(/Wednesday was a holiday/)).toBeInTheDocument()
})

test('a week of hours is entered for a deployment billed by the hour', async () => {
  const { sent } = timesheetsApi()
  const user = userEvent.setup()
  render(<App initialPath="/timesheets" />)

  await user.click(await screen.findByRole('button', { name: 'New timesheet' }))
  const dialog = await screen.findByRole('dialog', { name: 'New timesheet' })
  await user.click(within(dialog).getByRole('button', { name: /Deployment/ }))
  expect(screen.queryByRole('option', { name: /Jonah Reyes/ })).not.toBeInTheDocument()
  await user.click(await screen.findByRole('option', { name: /Maya Lindqvist/ }))
  await user.type(within(dialog).getByLabelText('Week starting'), '2026-11-09')
  for (const day of ['Mon', 'Tue', 'Wed', 'Thu', 'Fri']) {
    await user.clear(within(dialog).getByLabelText(day))
    await user.type(within(dialog).getByLabelText(day), '7.5')
  }
  await user.click(within(dialog).getByRole('button', { name: 'Save draft' }))

  await waitFor(() =>
    expect(sent).toContainEqual({
      url: '/api/timesheets',
      body: { deploymentId: 'd1', weekStart: '2026-11-09', hours: [7.5, 7.5, 7.5, 7.5, 7.5, 0, 0] },
    }),
  )
})

test('a draft is submitted to the client', async () => {
  const { sent } = timesheetsApi()
  const user = userEvent.setup()
  render(<App initialPath="/timesheets" />)

  const draft = await screen.findByRole('row', { name: /2 Nov 2026/ })
  await user.click(within(draft).getByRole('button', { name: /Submit/ }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/timesheets/t1/submit', body: null }))
})

test('the client rejects a week with a comment', async () => {
  const { sent } = timesheetsApi(
    signedInAs({
      kind: 'Portal',
      clientId: 'c2',
      client: { id: 'c2', name: 'Brightwater Logistics' },
      permissions: ['portal.timesheets.approve'],
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/portal/timesheets" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  await user.click(within(row).getByRole('button', { name: /Reject/ }))
  const dialog = await screen.findByRole('dialog', { name: /Reject/ })
  await user.click(within(dialog).getByRole('button', { name: 'Reject' }))
  expect(await within(dialog).findByText('Say what needs correcting.')).toBeInTheDocument()
  await user.type(within(dialog).getByLabelText('Comment'), 'Friday was a public holiday')
  await user.click(within(dialog).getByRole('button', { name: 'Reject' }))

  await waitFor(() =>
    expect(sent).toContainEqual({ url: '/api/portal/timesheets/t1/reject', body: { comment: 'Friday was a public holiday' } }),
  )
})
