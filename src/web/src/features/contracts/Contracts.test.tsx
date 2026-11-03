import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { problem, server, signedInAs } from '@/test/server'

const priya = {
  id: 'u-priya',
  displayName: 'Priya Natarajan',
  email: 'accounts@harborpine.demo',
}

const contract = {
  id: 'k1',
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  reference: 'MSA-2026-001',
  startDate: '2026-01-01',
  endDate: '2027-12-31',
  status: 'Active',
  paymentTermsDays: 30,
  autoRenew: true,
  renewalTermMonths: 12,
  rateLines: [
    {
      id: 'r1',
      roleTitle: 'QA Analyst',
      billingModel: 'Hourly',
      rate: 18.5,
      effectiveFrom: '2026-01-01',
      effectiveTo: null,
    },
    {
      id: 'r2',
      roleTitle: 'Senior Developer',
      billingModel: 'PerSeatMonthly',
      rate: 4200,
      effectiveFrom: '2026-01-01',
      effectiveTo: null,
    },
  ],
}

function contractsApi(permissions = ['clients.view', 'contracts.view', 'contracts.manage']) {
  const queries: URLSearchParams[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/contracts', ({ request }) => {
      queries.push(new URL(request.url).searchParams)
      const { id, clientId, clientName, reference, startDate, endDate, status, autoRenew } = contract
      const item = {
        id,
        clientId,
        clientName,
        reference,
        startDate,
        endDate,
        status,
        autoRenew,
      }
      return HttpResponse.json({
        items: [item],
        page: 1,
        pageSize: 25,
        total: 1,
      })
    }),
    http.get('/api/contracts/renewals-due', ({ request }) => {
      queries.push(new URL(request.url).searchParams)
      return HttpResponse.json([
        {
          id: 'k2',
          clientId: 'c3',
          clientName: 'Kestrel Retail Group',
          reference: 'MSA-2024-012',
          endDate: '2026-11-23',
          daysLeft: 20,
          autoRenew: false,
        },
      ])
    }),
    http.get('/api/contracts/:id', () => HttpResponse.json(contract)),
    http.get('/api/clients/:id/contacts', () => HttpResponse.json([])),
    http.get('/api/clients/:id/portal-users', () => HttpResponse.json([])),
    http.get('/api/clients/:id', ({ params }) =>
      HttpResponse.json({
        id: params.id,
        name: 'Brightwater Logistics',
        status: 'Active',
        industry: null,
        country: null,
        website: null,
        createdAt: '2026-01-05T00:00:00Z',
        health: { colour: 'Green', reasons: [], isOverridden: false },
        accountManager: priya,
        accountTeam: [priya],
      }),
    ),
  )
  return { queries }
}

test('lists contracts with their client, dates and status', async () => {
  contractsApi()

  render(<App initialPath="/contracts" />)

  const row = await screen.findByRole('row', { name: /MSA-2026-001/ })
  expect(within(row).getByText('Brightwater Logistics')).toBeInTheDocument()
  expect(within(row).getByText('Active')).toBeInTheDocument()
  expect(within(row).getByText('31 Dec 2027')).toBeInTheDocument()
})

test('the contract page shows the rate card in the company currency', async () => {
  contractsApi()

  render(<App initialPath="/contracts/k1" />)

  const card = await screen.findByRole('table', { name: 'Rate card' })
  const senior = within(card).getByRole('row', { name: /Senior Developer/ })
  expect(within(senior).getByText('$4,200.00')).toBeInTheDocument()
  expect(within(senior).getByText('Per seat, monthly')).toBeInTheDocument()
  expect(within(within(card).getByRole('row', { name: /QA Analyst/ })).getByText('Hourly')).toBeInTheDocument()
})

test("a client's contracts are listed on the client page, and a new one can be made there", async () => {
  const { queries } = contractsApi()
  let sent: unknown
  server.use(
    http.post('/api/contracts', async ({ request }) => {
      sent = await request.json()
      return HttpResponse.json({ id: 'k1' }, { status: 201 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c2" />)

  const section = await screen.findByRole('region', { name: 'Contracts' })
  expect(await within(section).findByRole('link', { name: /MSA-2026-001/ })).toBeInTheDocument()
  expect(queries.at(-1)?.get('clientId')).toBe('c2')

  await user.click(within(section).getByRole('button', { name: 'New contract' }))
  const dialog = await screen.findByRole('dialog', { name: 'New contract' })
  await user.type(within(dialog).getByLabelText('Reference'), 'MSA-2026-002')
  await user.type(within(dialog).getByLabelText('Start date'), '2026-03-01')
  await user.type(within(dialog).getByLabelText('End date'), '2027-02-28')
  await user.click(within(dialog).getByRole('button', { name: 'Create contract' }))

  expect(await screen.findByRole('heading', { name: 'MSA-2026-001' })).toBeInTheDocument()
  expect(sent).toMatchObject({
    clientId: 'c2',
    reference: 'MSA-2026-002',
    startDate: '2026-03-01',
    endDate: '2027-02-28',
    paymentTermsDays: 30,
    autoRenew: false,
  })
})

test('a rate that clashes with an existing one shows the reason on the field', async () => {
  contractsApi()
  server.use(
    http.post('/api/contracts/:id/rate-lines', () =>
      HttpResponse.json(
        {
          status: 400,
          title: 'One or more validation errors occurred.',
          errors: {
            effectiveFrom: ['Senior Developer already has a rate from 2026-01-01.'],
          },
        },
        {
          status: 400,
          headers: { 'Content-Type': 'application/problem+json' },
        },
      ),
    ),
  )
  const user = userEvent.setup()
  render(<App initialPath="/contracts/k1" />)

  await user.click(await screen.findByRole('button', { name: 'Add rate' }))
  const dialog = await screen.findByRole('dialog', { name: 'Add rate' })
  await user.type(within(dialog).getByLabelText('Role'), 'Senior Developer')
  await user.type(within(dialog).getByLabelText(/^Rate/), '4500')
  await user.type(within(dialog).getByLabelText('From'), '2026-06-01')
  await user.click(within(dialog).getByRole('button', { name: 'Add rate' }))

  expect(await within(dialog).findByText(/already has a rate/)).toBeInTheDocument()
})

test('a rate can be ended on a chosen day', async () => {
  contractsApi()
  let sent: unknown
  server.use(
    http.patch('/api/rate-lines/:id', async ({ request, params }) => {
      sent = { id: params.id, ...((await request.json()) as object) }
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/contracts/k1" />)

  await user.click(await screen.findByRole('button', { name: 'End Senior Developer rate' }))
  const dialog = await screen.findByRole('dialog', { name: 'End rate' })
  await user.type(within(dialog).getByLabelText('Last day'), '2026-06-30')
  await user.click(within(dialog).getByRole('button', { name: 'End rate' }))

  await waitFor(() => expect(sent).toEqual({ id: 'r2', effectiveTo: '2026-06-30' }))
})

test('people who can only view contracts cannot change them', async () => {
  contractsApi(['clients.view', 'contracts.view'])

  render(<App initialPath="/contracts/k1" />)

  await screen.findByRole('table', { name: 'Rate card' })
  expect(screen.queryByRole('button', { name: 'Add rate' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Edit terms' })).not.toBeInTheDocument()
})

test('a contract the user cannot see shows a not-found message', async () => {
  contractsApi()
  server.use(http.get('/api/contracts/:id', () => problem(404, 'Not Found')))

  render(<App initialPath="/contracts/missing" />)

  expect(await screen.findByText(/could not be found/i)).toBeInTheDocument()
})

test('renewals due lists contracts ending soon, and the window can be narrowed', async () => {
  const { queries } = contractsApi()
  const user = userEvent.setup()
  render(<App initialPath="/contracts" />)

  const due = await screen.findByRole('region', { name: 'Renewals due' })
  const kestrel = await within(due).findByRole('listitem', { name: /Kestrel Retail Group/ })
  expect(within(kestrel).getByText('20 days left')).toBeInTheDocument()
  expect(within(kestrel).getByText('Manual renewal')).toBeInTheDocument()

  await user.click(within(due).getByRole('radio', { name: '30 days' }))

  await waitFor(() =>
    expect(
      queries
        .filter((q) => q.has('window'))
        .at(-1)
        ?.get('window'),
    ).toBe('30'),
  )
})
