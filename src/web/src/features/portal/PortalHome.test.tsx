import { render, screen } from '@testing-library/react'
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
  expect(await screen.findByRole('link', { name: /2 timesheets to approve/ })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: /1 request waiting on you/ })).toBeInTheDocument()
  expect(screen.queryByText(/invoices/i)).not.toBeInTheDocument()
})
