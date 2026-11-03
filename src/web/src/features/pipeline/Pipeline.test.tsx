import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const tom = { id: 'u-tom', displayName: 'Tom Whitaker', email: 'sales@harborpine.demo' }

const deal = (overrides: Record<string, unknown>) => ({
  id: 'd1',
  title: 'Student services team',
  kind: 'NewClient',
  stage: 'Lead',
  clientId: 'c7',
  clientName: 'Tallis Education',
  owner: tom,
  seats: 5,
  roleTitle: 'Customer Support Agent',
  monthlyRate: 1850,
  monthlyValue: 9250,
  weightedValue: 925,
  probabilityPercent: 10,
  expectedCloseDate: '2026-12-15',
  closedOn: null,
  lostReason: null,
  contractId: null,
  ...overrides,
})

const deals = [
  deal({}),
  deal({
    id: 'd2',
    title: 'Claims team expansion',
    kind: 'Expansion',
    stage: 'Negotiation',
    clientId: 'c4',
    clientName: 'Halden Insurance',
    monthlyValue: 11250,
    weightedValue: 8437.5,
    probabilityPercent: 75,
  }),
]

function pipelineApi(permissions = ['pipeline.view', 'pipeline.manage', 'clients.view']) {
  const queries: URLSearchParams[] = []
  const sent: { url: string; body: unknown }[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/deals', ({ request }) => {
      queries.push(new URL(request.url).searchParams)
      return HttpResponse.json({ items: deals, page: 1, pageSize: 100, total: deals.length })
    }),
    http.get('/api/deals/forecast', () =>
      HttpResponse.json({
        stages: [
          { stage: 'Lead', probabilityPercent: 10, count: 1, monthlyValue: 9250, weightedValue: 925 },
          { stage: 'Qualified', probabilityPercent: 25, count: 0, monthlyValue: 0, weightedValue: 0 },
          { stage: 'Proposal', probabilityPercent: 50, count: 0, monthlyValue: 0, weightedValue: 0 },
          { stage: 'Negotiation', probabilityPercent: 75, count: 1, monthlyValue: 11250, weightedValue: 8437.5 },
        ],
        monthlyTotal: 20500,
        weightedTotal: 9362.5,
      }),
    ),
    http.get('/api/deals/:id', ({ params }) => HttpResponse.json(deals.find((d) => d.id === params.id))),
    http.get('/api/clients', () =>
      HttpResponse.json({
        items: [
          { id: 'c7', name: 'Tallis Education', status: 'Prospect', industry: null, country: null, accountManager: tom },
          { id: 'c4', name: 'Halden Insurance', status: 'Active', industry: null, country: null, accountManager: tom },
        ],
        page: 1,
        pageSize: 100,
        total: 2,
      }),
    ),
    http.get('/api/clients/team-options', () => HttpResponse.json([tom])),
    http.post('/api/deals', async ({ request }) => {
      sent.push({ url: request.url, body: await request.json() })
      return HttpResponse.json({ id: 'd1' }, { status: 201 })
    }),
    http.post('/api/deals/:id/stage', async ({ request }) => {
      sent.push({ url: request.url, body: await request.json() })
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return { queries, sent }
}

test('the board shows open deals by stage with each stage’s weighted total', async () => {
  pipelineApi()

  render(<App initialPath="/pipeline" />)

  const negotiation = await screen.findByRole('region', { name: /Negotiation/ })
  expect(within(negotiation).getByText('Claims team expansion')).toBeInTheDocument()
  expect(within(negotiation).getByText('$8,437.50 weighted')).toBeInTheDocument()
  expect(within(screen.getByRole('region', { name: /Lead/ })).getByText('Tallis Education')).toBeInTheDocument()
  expect(screen.getByText('$9,362.50')).toBeInTheDocument()
})

test('the list view shows every deal in a table, and the view is kept in the address', async () => {
  const { queries } = pipelineApi()
  const user = userEvent.setup()
  render(<App initialPath="/pipeline" />)

  await user.click(await screen.findByRole('radio', { name: 'List' }))

  const row = await screen.findByRole('row', { name: /Claims team expansion/ })
  expect(within(row).getByText('$11,250.00')).toBeInTheDocument()
  await waitFor(() => expect(queries.at(-1)?.get('open')).toBeNull())
})

test('a deal’s page shows its value, and its stage can be changed', async () => {
  const { sent } = pipelineApi()
  const user = userEvent.setup()
  render(<App initialPath="/pipeline" />)

  await user.click(await screen.findByRole('link', { name: 'Claims team expansion' }))
  expect(await screen.findByRole('heading', { name: 'Claims team expansion' })).toBeInTheDocument()
  expect(screen.getByText('$11,250.00 a month')).toBeInTheDocument()

  await user.click(screen.getByRole('button', { name: /Stage/ }))
  await user.click(await screen.findByRole('option', { name: 'Proposal' }))

  await waitFor(() => expect(sent).toContainEqual({ url: expect.stringMatching(/\/api\/deals\/d2\/stage$/), body: { stage: 'Proposal' } }))
})

test('a new deal for a prospect is a new-client deal', async () => {
  const { sent } = pipelineApi()
  const user = userEvent.setup()
  render(<App initialPath="/pipeline" />)

  await user.click(await screen.findByRole('button', { name: 'New deal' }))
  const dialog = await screen.findByRole('dialog', { name: 'New deal' })
  await user.click(within(dialog).getByRole('button', { name: /Client/ }))
  await user.click(await screen.findByRole('option', { name: 'Tallis Education' }))
  await user.type(within(dialog).getByLabelText('Title'), 'Student services team')
  await user.type(within(dialog).getByLabelText('Seats'), '5')
  await user.type(within(dialog).getByLabelText('Role'), 'Customer Support Agent')
  await user.type(within(dialog).getByLabelText(/^Monthly rate per seat/), '1850')
  await user.type(within(dialog).getByLabelText('Expected close'), '2026-12-15')
  await user.click(within(dialog).getByRole('button', { name: /Owner/ }))
  await user.click(await screen.findByRole('option', { name: 'Tom Whitaker' }))
  await user.click(within(dialog).getByRole('button', { name: 'Create deal' }))

  await waitFor(() =>
    expect(sent[0]?.body).toEqual({
      clientId: 'c7',
      kind: 'NewClient',
      title: 'Student services team',
      ownerId: 'u-tom',
      seats: 5,
      roleTitle: 'Customer Support Agent',
      monthlyRate: 1850,
      expectedCloseDate: '2026-12-15',
    }),
  )
})

test('people who can only view the pipeline cannot open or move deals', async () => {
  pipelineApi(['pipeline.view'])

  render(<App initialPath="/deals/d2" />)

  expect(await screen.findByRole('heading', { name: 'Claims team expansion' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /Stage/ })).not.toBeInTheDocument()
})

test('winning a deal confirms first, then says what recruitment will get', async () => {
  const { sent } = pipelineApi()
  server.use(
    http.post('/api/deals/:id/win', ({ request }) => {
      sent.push({ url: request.url, body: null })
      return HttpResponse.json({
        headcountRequest: { id: 'h1', status: 'AwaitingContract', roleTitle: 'Customer Support Agent', positions: 5, rateLineId: null },
      })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/deals/d1" />)

  await user.click(await screen.findByRole('button', { name: 'Mark as won' }))
  const confirm = await screen.findByRole('alertdialog', { name: 'Mark as won' })
  expect(within(confirm).getByText(/Tallis Education becomes a client/)).toBeInTheDocument()
  await user.click(within(confirm).getByRole('button', { name: 'Mark as won' }))

  const outcome = await screen.findByRole('status')
  expect(outcome).toHaveTextContent(/headcount request for 5 Customer Support Agent positions/)
  expect(outcome).toHaveTextContent(/waits for a contract with a rate for this role/)
  expect(sent.some((s) => s.url.endsWith('/api/deals/d1/win'))).toBe(true)
})

test('losing a deal asks for the reason', async () => {
  pipelineApi()
  let body: unknown
  server.use(
    http.post('/api/deals/:id/lose', async ({ request }) => {
      body = await request.json()
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/deals/d1" />)

  await user.click(await screen.findByRole('button', { name: 'Mark as lost' }))
  const dialog = await screen.findByRole('dialog', { name: 'Mark as lost' })
  await user.click(within(dialog).getByRole('button', { name: 'Mark as lost' }))
  expect(await within(dialog).findByText('Say why the deal was lost.')).toBeInTheDocument()

  await user.type(within(dialog).getByLabelText('Reason'), 'Chose an in-house team')
  await user.click(within(dialog).getByRole('button', { name: 'Mark as lost' }))

  await waitFor(() => expect(body).toEqual({ reason: 'Chose an in-house team' }))
})
