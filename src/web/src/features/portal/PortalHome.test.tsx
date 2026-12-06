import { render, screen, within } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

test('the portal home lists what needs the client, and leaves out what they cannot open', async () => {
  server.use(
    http.get('/api/me', () =>
      HttpResponse.json(
        signedInAs({
          kind: 'Portal',
          clientId: 'c2',
          client: { id: 'c2', name: 'Brightwater Logistics' },
          permissions: ['portal.team.view', 'portal.timesheets.approve', 'portal.requests.manage'],
        }),
      ),
    ),
    http.get('/api/portal/home', () =>
      HttpResponse.json({
        team: 6,
        startingSoon: 1,
        timesheetsToApprove: 2,
        openRequests: 4,
        waitingOnYou: 1,
        candidatesToReview: null,
        invoicesDue: null,
        invoicesOverdue: null,
      }),
    ),
  )

  render(<App initialPath="/portal" />)

  expect(await screen.findByText(/Brightwater Logistics: your account with/)).toBeInTheDocument()
  expect(await screen.findByText('3 items waiting on you')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: /2 timesheets to approve/ })).toHaveTextContent('Due this period')
  expect(screen.getByRole('link', { name: /1 request waiting on you/ })).toHaveTextContent('SLA paused')
  expect(screen.getByRole('link', { name: /6 people on your team/ })).toHaveTextContent('5 active now · 1 starting soon')
  expect(screen.getByRole('link', { name: /4 open requests/ })).toHaveTextContent('3 with your account team · 1 waiting on you')
  expect(screen.queryByText(/invoices/i)).not.toBeInTheDocument()
})

test('portal home ranks attention badges without warning triangles on shortlisted or non-overdue items', async () => {
  server.use(
    http.get('/api/me', () =>
      HttpResponse.json(
        signedInAs({
          kind: 'Portal',
          clientId: 'c2',
          client: { id: 'c2', name: 'Brightwater Logistics' },
          permissions: ['portal.team.view', 'portal.timesheets.approve', 'portal.requests.manage', 'portal.candidates.review'],
        }),
      ),
    ),
    http.get('/api/portal/home', () =>
      HttpResponse.json({
        team: 8,
        startingSoon: 2,
        timesheetsToApprove: 3,
        openRequests: 2,
        waitingOnYou: 1,
        candidatesToReview: 2,
        invoicesDue: null,
        invoicesOverdue: null,
      }),
    ),
  )

  render(<App initialPath="/portal" />)

  const attentionList = await screen.findByRole('list', { name: 'Needs your attention' })
  const items = within(attentionList).getAllByRole('listitem')
  expect(items.map((el) => el.textContent)).toEqual([
    expect.stringContaining('SLA paused'),
    expect.stringContaining('Due this period'),
    expect.stringContaining('Shortlisted'),
  ])

  // Warning triangles (<polygon>) appear only on SLA paused (warn), never on Due this period (info) or Shortlisted (ok).
  expect(items[0]!.querySelector('polygon')).not.toBeNull()
  expect(items[1]!.querySelector('polygon')).toBeNull()
  expect(items[2]!.querySelector('polygon')).toBeNull()

  expect(screen.getByRole('link', { name: /2 open requests/ })).toHaveTextContent('1 with your account team · 1 waiting on you')
  expect(screen.getByRole('link', { name: /8 people on your team/ })).toHaveTextContent('6 active now · 2 starting soon')
})
