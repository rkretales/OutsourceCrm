import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const months = Array.from({ length: 12 }, (_, i) => `2026-${String(i + 1).padStart(2, '0')}`)

function dashboardsApi(permissions: string[]) {
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/dashboards/workforce', () =>
      HttpResponse.json({
        placed: 58,
        startingSoon: 3,
        onBench: 4,
        averageDaysOnBench: 12.5,
        utilisationPercent: 93.5,
        attrition90DaysPercent: 3.4,
        headcountByMonth: months.map((month, i) => ({ month, count: 40 + i })),
      }),
    ),
    http.get('/api/dashboards/accounts', () =>
      HttpResponse.json({
        clients: [
          { clientId: 'c4', name: 'Northgate Health', colour: 'Red', reasons: ['2 SLA breaches in the last 30 days'] },
          { clientId: 'c2', name: 'Brightwater Logistics', colour: 'Green', reasons: [] },
        ],
        renewalsDue90Days: 3,
        openRequests: 7,
        requestsAtRiskOrBreached: 2,
        breaches30Days: 2,
      }),
    ),
    http.get('/api/dashboards/financial', () =>
      HttpResponse.json({
        revenueByMonth: months.map((month, i) => ({ month, amount: 90000 + i * 1000 })),
        outstanding: 48250,
        overdue: 12100,
        lastMonth: { month: '2026-10', billable: 101000, staffCost: 52520, margin: 48480, marginPercent: 48 },
      }),
    ),
    http.get('/api/dashboards/sales', () =>
      HttpResponse.json({
        weightedForecast: 27420,
        openDeals: 5,
        openMonthlyValue: 61300,
        won90Days: 2,
        wonMonthlyValue90Days: 8300,
        lost90Days: 1,
        winRatePercent: 66.7,
        stages: [{ stage: 'Lead', probabilityPercent: 10, count: 1, monthlyValue: 11250, weightedValue: 1125 }],
      }),
    ),
  )
}

test('the home page shows the dashboards the user can open', async () => {
  dashboardsApi(['reports.operational', 'pipeline.view'])

  render(<App initialPath="/" />)

  const workforce = await screen.findByRole('region', { name: 'Workforce' })
  await waitFor(() => expect(screen.getByText('58')).toBeInTheDocument())
  await waitFor(() => expect(workforce).toHaveTextContent('93.5%'))
  await waitFor(() => expect(screen.getByRole('region', { name: 'Sales' })).toHaveTextContent('66.7%'))
  expect(screen.queryByRole('region', { name: 'Finance' })).not.toBeInTheDocument()
})

test('account health lists the clients needing attention first, with the reasons', async () => {
  dashboardsApi(['reports.operational'])

  render(<App initialPath="/" />)

  const accounts = await screen.findByRole('region', { name: 'Accounts' })
  const first = within(await within(accounts).findByRole('list', { name: 'Client health' })).getAllByRole('listitem')[0]!
  expect(first).toHaveTextContent('Northgate Health')
  expect(first).toHaveTextContent('2 SLA breaches in the last 30 days')
})

test('the finance dashboard shows revenue by month as a chart with a table behind it', async () => {
  dashboardsApi(['reports.financial', 'rates.view'])

  render(<App initialPath="/" />)

  const finance = await screen.findByRole('region', { name: 'Finance' })
  expect(await within(finance).findByRole('img', { name: /Invoiced revenue/ })).toBeInTheDocument()
  expect(within(finance).getByText('48%')).toBeInTheDocument()
  expect(within(finance).getByRole('table', { name: 'Invoiced revenue by month' })).toBeInTheDocument()
})

test('a client health colour can be set by hand with a note', async () => {
  let sent: unknown
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions: ['clients.view', 'clients.manage'] }))),
    http.get('/api/clients/:id/contacts', () => HttpResponse.json([])),
    http.get('/api/clients/:id/portal-users', () => HttpResponse.json([])),
    http.get('/api/clients/team-options', () => HttpResponse.json([])),
    http.get('/api/clients/:id', () =>
      HttpResponse.json({
        id: 'c4',
        name: 'Northgate Health',
        status: 'Active',
        industry: null,
        country: null,
        website: null,
        createdAt: '2026-01-05T00:00:00Z',
        accountManager: { id: 'u1', displayName: 'Priya Natarajan', email: 'p@x' },
        accountTeam: [{ id: 'u1', displayName: 'Priya Natarajan', email: 'p@x' }],
        health: { colour: 'Red', reasons: ['2 SLA breaches in the last 30 days'], isOverridden: false },
      }),
    ),
    http.post('/api/clients/:id/health-override', async ({ request }) => {
      sent = await request.json()
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c4" />)

  const health = await screen.findByRole('region', { name: 'Health' })
  expect(within(health).getByText('2 SLA breaches in the last 30 days')).toBeInTheDocument()
  await user.click(within(health).getByRole('button', { name: 'Set by hand' }))
  const dialog = await screen.findByRole('dialog', { name: 'Set health by hand' })
  await user.click(within(dialog).getByRole('radio', { name: 'Amber' }))
  await user.type(within(dialog).getByLabelText('Note'), 'Breaches were caused by their own outage')
  await user.click(within(dialog).getByRole('button', { name: 'Save' }))

  await waitFor(() => expect(sent).toEqual({ colour: 'Amber', note: 'Breaches were caused by their own outage' }))
})
