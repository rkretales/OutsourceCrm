import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const sla = (state: string, elapsedHours: number, targetHours: number) => ({ state, elapsedHours, targetHours, breachedAt: null })

const request = {
  id: 'q1',
  title: 'Laptop for the new starter',
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  category: 'General',
  priority: 'P2',
  status: 'Open',
  assignee: null,
  createdAt: '2026-11-03T08:00:00Z',
  firstResponse: sla('AtRisk', 3.4, 4),
  resolution: sla('OnTrack', 3.4, 24),
  messages: [
    {
      id: 'm1',
      authorName: 'Rosa Field',
      fromCompany: false,
      isInternalNote: false,
      body: 'Can Jonah get a laptop by Monday?',
      at: '2026-11-03T08:00:00Z',
    },
    {
      id: 'm2',
      authorName: 'Grace Adeyemi',
      fromCompany: true,
      isInternalNote: true,
      body: 'Check budget with finance',
      at: '2026-11-03T09:00:00Z',
    },
  ],
  history: [{ status: 'Open', at: '2026-11-03T08:00:00Z' }],
}

function requestsApi(me = signedInAs({ permissions: ['requests.view', 'requests.manage', 'clients.view'] })) {
  const sent: { url: string; body: unknown }[] = []
  const record = async (r: Request, response: Response) => {
    sent.push({ url: new URL(r.url).pathname, body: await r.json().catch(() => null) })
    return response
  }
  const item = Object.fromEntries(Object.entries(request).filter(([key]) => key !== 'messages' && key !== 'history'))
  server.use(
    http.get('/api/me', () => HttpResponse.json(me)),
    http.get('/api/requests', () => HttpResponse.json({ items: [item], page: 1, pageSize: 25, total: 1 })),
    http.get('/api/requests/:id', () => HttpResponse.json(request)),
    http.post('/api/requests/:id/messages', ({ request: r }) => record(r, HttpResponse.json({ id: 'm9' }, { status: 201 }))),
    http.post('/api/requests/:id/status', ({ request: r }) => record(r, new HttpResponse(null, { status: 204 }))),
    http.get('/api/portal/requests', () => HttpResponse.json({ items: [item], page: 1, pageSize: 25, total: 1 })),
    http.get('/api/portal/requests/:id', () => HttpResponse.json({ ...request, messages: [request.messages[0]] })),
    http.post('/api/portal/requests', ({ request: r }) => record(r, HttpResponse.json({ id: 'q2' }, { status: 201 }))),
    http.post('/api/portal/requests/:id/messages', ({ request: r }) => record(r, HttpResponse.json({ id: 'm8' }, { status: 201 }))),
  )
  return { sent }
}

test('requests show their priority and how their SLA targets stand', async () => {
  requestsApi()

  render(<App initialPath="/requests" />)

  const row = await screen.findByRole('row', { name: /Laptop for the new starter/ })
  expect(within(row).getByText('P2')).toBeInTheDocument()
  expect(within(row).getByText(/Response at risk/)).toBeInTheDocument()
})

test('the thread marks internal notes, and a reply can be posted as one', async () => {
  const { sent } = requestsApi()
  const user = userEvent.setup()
  render(<App initialPath="/requests/q1" />)

  const note = await screen.findByRole('article', { name: /Grace Adeyemi/ })
  expect(within(note).getByText('Internal note')).toBeInTheDocument()

  await user.type(screen.getByLabelText('Reply'), 'Ordered, arriving Friday.')
  await user.click(screen.getByRole('button', { name: 'Send reply' }))

  await waitFor(() =>
    expect(sent).toContainEqual({ url: '/api/requests/q1/messages', body: { body: 'Ordered, arriving Friday.', internalNote: false } }),
  )
})

test('the status moves on from the request page', async () => {
  const { sent } = requestsApi()
  const user = userEvent.setup()
  render(<App initialPath="/requests/q1" />)

  await user.click(await screen.findByRole('button', { name: /Move to/ }))
  await user.click(await screen.findByRole('menuitem', { name: 'In progress' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/requests/q1/status', body: { status: 'InProgress' } }))
})

test('a client raises a request from the portal', async () => {
  const { sent } = requestsApi(
    signedInAs({
      kind: 'Portal',
      clientId: 'c2',
      client: { id: 'c2', name: 'Brightwater Logistics' },
      permissions: ['portal.requests.manage'],
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/portal/requests" />)

  await user.click(await screen.findByRole('button', { name: 'New request' }))
  const dialog = await screen.findByRole('dialog', { name: 'New request' })
  await user.type(within(dialog).getByLabelText('Subject'), 'Access card for Jonah')
  await user.type(within(dialog).getByLabelText('Details'), 'He starts on Monday.')
  await user.click(within(dialog).getByRole('button', { name: 'Send request' }))

  await waitFor(() =>
    expect(sent).toContainEqual({
      url: '/api/portal/requests',
      body: { title: 'Access card for Jonah', category: 'General', priority: 'P3', body: 'He starts on Monday.' },
    }),
  )
})
