import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const priya = { id: 'u-priya', displayName: 'Priya Natarajan', email: 'accounts@harborpine.demo' }
const tom = { id: 'u-tom', displayName: 'Tom Whitaker', email: 'sales@harborpine.demo' }

const allClients = [
  { id: 'c1', name: 'Acme Retail', status: 'Active', industry: 'Retail', country: 'US', accountManager: priya },
  { id: 'c2', name: 'Brightwater Logistics', status: 'Active', industry: 'Logistics', country: 'AU', accountManager: priya },
  { id: 'c3', name: 'Northgate Health', status: 'Prospect', industry: 'Healthcare', country: 'GB', accountManager: tom },
]

function clientsApi(permissions = ['clients.view', 'clients.manage']) {
  const queries: URLSearchParams[] = []
  const created: unknown[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/clients', ({ request }) => {
      const query = new URL(request.url).searchParams
      queries.push(query)
      const search = query.get('search')?.toLowerCase() ?? ''
      const items = allClients.filter((c) => c.name.toLowerCase().includes(search))
      return HttpResponse.json({ items, page: 1, pageSize: 25, total: items.length })
    }),
    http.get('/api/clients/team-options', () => HttpResponse.json([priya, tom])),
    http.get('/api/clients/:id/contacts', () => HttpResponse.json([])),
    http.get('/api/clients/:id', ({ params }) => {
      const client = allClients.find((c) => c.id === params.id) ?? { ...allClients[0]!, id: params.id, name: 'Harbourview Hotels' }
      return HttpResponse.json({
        ...client,
        website: null,
        createdAt: '2026-01-05T00:00:00Z',
        health: { colour: 'Green', reasons: [], isOverridden: false },
        accountTeam: [client.accountManager, tom],
      })
    }),
    http.post('/api/clients', async ({ request }) => {
      created.push(await request.json())
      return HttpResponse.json({ id: 'c-new' }, { status: 201 })
    }),
  )
  return { queries, created }
}

test('lists clients with their status, full country name and account manager', async () => {
  clientsApi()

  render(<App initialPath="/clients" />)

  const row = await screen.findByRole('row', { name: /Northgate Health/ })
  expect(within(row).getByText('Prospect')).toBeInTheDocument()
  expect(within(row).getByText('United Kingdom')).toBeInTheDocument()
  expect(within(row).getByText('Tom Whitaker')).toBeInTheDocument()
})

test('shows a single active sort chevron only on the currently sorted column', async () => {
  clientsApi()
  const user = userEvent.setup()
  render(<App initialPath="/clients" />)

  const table = await screen.findByRole('table', { name: 'Clients' })
  const headers = within(table).getAllByRole('columnheader')
  expect(headers.every((th) => th.querySelector('svg') === null)).toBe(true)

  await user.click(within(table).getByRole('button', { name: 'Country' }))
  const countryHeader = within(table).getByRole('columnheader', { name: 'Country' })
  expect(countryHeader).toHaveAttribute('aria-sort', 'ascending')
  expect(headers.filter((th) => th.querySelector('svg') !== null)).toEqual([countryHeader])

  const bodyRows = within(table).getAllByRole('row').slice(1)
  expect(bodyRows.map((r) => r.textContent)).toEqual([
    expect.stringContaining('Australia'),
    expect.stringContaining('United Kingdom'),
    expect.stringContaining('United States'),
  ])
})

test('searching asks the API for matching clients', async () => {
  const { queries } = clientsApi()
  const user = userEvent.setup()
  render(<App initialPath="/clients" />)

  await user.type(await screen.findByRole('searchbox', { name: 'Search clients' }), 'north')

  await waitFor(() => expect(screen.queryByRole('row', { name: /Acme Retail/ })).not.toBeInTheDocument())
  expect(screen.getByRole('row', { name: /Northgate Health/ })).toBeInTheDocument()
  expect(queries.at(-1)?.get('search')).toBe('north')
})

test('creating a client opens its page', async () => {
  const { created } = clientsApi()
  const user = userEvent.setup()
  render(<App initialPath="/clients" />)

  await user.click(await screen.findByRole('button', { name: 'New client' }))
  const dialog = await screen.findByRole('dialog', { name: 'New client' })
  await user.type(within(dialog).getByLabelText('Name'), 'Harbourview Hotels')
  await user.click(within(dialog).getByRole('button', { name: /Account manager/ }))
  await user.click(await screen.findByRole('option', { name: 'Priya Natarajan' }))
  await user.click(within(dialog).getByRole('button', { name: 'Create client' }))

  expect(await screen.findByRole('heading', { name: 'Harbourview Hotels' })).toBeInTheDocument()
  expect(created[0]).toMatchObject({ name: 'Harbourview Hotels', status: 'Prospect', accountManagerId: 'u-priya' })
})

test('the client page shows the account team', async () => {
  clientsApi()

  render(<App initialPath="/clients/c2" />)

  expect(await screen.findByRole('heading', { name: 'Brightwater Logistics' })).toBeInTheDocument()
  const team = screen.getByRole('list', { name: 'Account team' })
  expect(within(team).getByText('Priya Natarajan')).toBeInTheDocument()
  expect(within(team).getByText('Account manager')).toBeInTheDocument()
})

test('people who can only view clients do not see the create button', async () => {
  clientsApi(['clients.view'])

  render(<App initialPath="/clients" />)

  await screen.findByRole('row', { name: /Acme Retail/ })
  expect(screen.queryByRole('button', { name: 'New client' })).not.toBeInTheDocument()
})

test('the account team can be changed from the client page', async () => {
  clientsApi()
  let sent: unknown
  server.use(
    http.put('/api/clients/:id/account-team', async ({ request }) => {
      sent = await request.json()
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c2" />)

  await user.click(await screen.findByRole('button', { name: 'Edit account team' }))
  const dialog = await screen.findByRole('dialog', { name: 'Account team' })
  expect(within(dialog).getByRole('checkbox', { name: /Priya Natarajan/ })).toBeDisabled()
  await user.click(within(dialog).getByRole('checkbox', { name: /Tom Whitaker/ }))
  await user.click(within(dialog).getByRole('button', { name: 'Save team' }))

  await waitFor(() => expect(sent).toEqual({ userIds: ['u-priya'] }))
})

test('the search is kept in the address, so the list can be bookmarked or shared', async () => {
  const { queries } = clientsApi()

  render(<App initialPath="/clients?search=north" />)

  expect(await screen.findByRole('searchbox', { name: 'Search clients' })).toHaveValue('north')
  await waitFor(() => expect(queries.at(-1)?.get('search')).toBe('north'))
})

test("a client's details, status and account manager can be edited", async () => {
  clientsApi()
  let sent: unknown
  server.use(
    http.patch('/api/clients/:id', async ({ request }) => {
      sent = await request.json()
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c3" />)

  await user.click(await screen.findByRole('button', { name: 'Edit client' }))
  const dialog = await screen.findByRole('dialog', { name: 'Edit Northgate Health' })
  await user.click(within(dialog).getByRole('radio', { name: 'Active client' }))
  await user.click(within(dialog).getByRole('button', { name: /Account manager/ }))
  await user.click(await screen.findByRole('option', { name: 'Priya Natarajan' }))
  await user.click(within(dialog).getByRole('button', { name: 'Save client' }))

  await waitFor(() => expect(sent).toMatchObject({ name: 'Northgate Health', status: 'Active', accountManagerId: 'u-priya' }))
})
