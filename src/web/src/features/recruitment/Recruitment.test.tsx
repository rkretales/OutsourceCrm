import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const request = {
  id: 'h1',
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  roleTitle: 'Support Agent',
  positions: 3,
  hires: 1,
  status: 'Open',
  rateLineId: 'r1',
  dealId: null,
  createdAt: '2026-10-01T09:00:00Z',
}

const application = (overrides: Record<string, unknown>) => ({
  id: 'a1',
  headcountRequestId: 'h1',
  candidateId: 'k1',
  candidateName: 'Maya Lindqvist',
  candidateEmail: 'maya@people.example',
  candidateHeadline: 'Support lead, 6 years',
  stage: 'Screening',
  reason: null,
  clientApproved: false,
  stageChangedAt: '2026-10-02T09:00:00Z',
  ...overrides,
})

const applications = [
  application({}),
  application({ id: 'a2', candidateId: 'k2', candidateName: 'Jonah Reyes', stage: 'Offer', clientApproved: true }),
]

function recruitmentApi(permissions = ['recruitment.view', 'recruitment.manage', 'clients.view']) {
  const sent: { url: string; body: unknown }[] = []
  const record = async ({ request: r }: { request: Request }, response: Response) => {
    sent.push({ url: new URL(r.url).pathname, body: await r.json().catch(() => null) })
    return response
  }
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/headcount-requests', () => HttpResponse.json({ items: [request], page: 1, pageSize: 25, total: 1 })),
    http.get('/api/headcount-requests/:id/applications', () => HttpResponse.json(applications)),
    http.get('/api/headcount-requests/:id', () => HttpResponse.json(request)),
    http.get('/api/candidates', () =>
      HttpResponse.json({
        items: [
          {
            id: 'k3',
            fullName: 'Ana Costa',
            email: 'ana@people.example',
            phone: null,
            headline: 'Bilingual support',
            createdAt: '2026-10-01T00:00:00Z',
          },
        ],
        page: 1,
        pageSize: 100,
        total: 1,
      }),
    ),
    http.post('/api/headcount-requests/:id/applications', (info) => record(info, HttpResponse.json({ id: 'a3' }, { status: 201 }))),
    http.post('/api/applications/:id/stage', (info) => record(info, new HttpResponse(null, { status: 204 }))),
    http.post('/api/applications/:id/hire', (info) =>
      record(info, HttpResponse.json({ staffMemberId: 's1', deploymentId: 'd1', deploymentStatus: 'Pending', startDate: '2026-11-17' })),
    ),
    http.post('/api/candidates', (info) => record(info, HttpResponse.json({ id: 'k9' }, { status: 201 }))),
  )
  return { sent }
}

test('headcount requests show their client, role and how many are filled', async () => {
  recruitmentApi()

  render(<App initialPath="/recruitment" />)

  const row = await screen.findByRole('row', { name: /Support Agent/ })
  expect(within(row).getByText('Brightwater Logistics')).toBeInTheDocument()
  expect(within(row).getByText('1 of 3')).toBeInTheDocument()
  expect(within(row).getByText('Open')).toBeInTheDocument()
})

test('a request’s page lists its candidates, and one can be moved to a later stage', async () => {
  const { sent } = recruitmentApi()
  const user = userEvent.setup()
  render(<App initialPath="/recruitment/requests/h1" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  await user.click(within(row).getByRole('button', { name: 'Move Maya Lindqvist' }))
  await user.click(await screen.findByRole('menuitem', { name: 'Submitted to client' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/applications/a1/stage', body: { stage: 'SubmittedToClient' } }))
})

test('a candidate with an offer is hired on an agreed start date', async () => {
  const { sent } = recruitmentApi()
  const user = userEvent.setup()
  render(<App initialPath="/recruitment/requests/h1" />)

  const row = await screen.findByRole('row', { name: /Jonah Reyes/ })
  await user.click(within(row).getByRole('button', { name: 'Hire Jonah Reyes' }))
  const dialog = await screen.findByRole('dialog', { name: 'Hire Jonah Reyes' })
  await user.type(within(dialog).getByLabelText('Start date'), '2026-11-17')
  await user.click(within(dialog).getByRole('button', { name: 'Hire' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/applications/a2/hire', body: { startDate: '2026-11-17' } }))
})

test('an existing candidate can be put forward for the request', async () => {
  const { sent } = recruitmentApi()
  const user = userEvent.setup()
  render(<App initialPath="/recruitment/requests/h1" />)

  await user.click(await screen.findByRole('button', { name: 'Add candidate' }))
  const dialog = await screen.findByRole('dialog', { name: 'Add candidate' })
  await user.type(within(dialog).getByRole('searchbox', { name: 'Find a candidate' }), 'ana')
  await user.click(await within(dialog).findByRole('radio', { name: /Ana Costa/ }))
  await user.click(within(dialog).getByRole('button', { name: 'Add to request' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/headcount-requests/h1/applications', body: { candidateId: 'k3' } }))
})

test('a new candidate whose email is taken shows the reason on the email field', async () => {
  recruitmentApi()
  server.use(
    http.post('/api/candidates', () =>
      HttpResponse.json(
        { status: 409, title: 'Candidate already exists', detail: 'A candidate with the email ana@people.example already exists.' },
        { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
      ),
    ),
  )
  const user = userEvent.setup()
  render(<App initialPath="/recruitment/candidates" />)

  await user.click(await screen.findByRole('button', { name: 'New candidate' }))
  const dialog = await screen.findByRole('dialog', { name: 'New candidate' })
  await user.type(within(dialog).getByLabelText('Full name'), 'Ana Costa')
  await user.type(within(dialog).getByLabelText('Email'), 'ana@people.example')
  await user.click(within(dialog).getByRole('button', { name: 'Add candidate' }))

  expect(await within(dialog).findByText(/already exists/)).toBeInTheDocument()
})

test('people who can only view recruitment see no actions', async () => {
  recruitmentApi(['recruitment.view'])

  render(<App initialPath="/recruitment/requests/h1" />)

  await screen.findByRole('row', { name: /Maya Lindqvist/ })
  expect(screen.queryByRole('button', { name: 'Add candidate' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /Move/ })).not.toBeInTheDocument()
})

test('an offer is unavailable until the client approves, and says so', async () => {
  recruitmentApi()
  const user = userEvent.setup()
  render(<App initialPath="/recruitment/requests/h1" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  await user.click(within(row).getByRole('button', { name: 'Move Maya Lindqvist' }))

  expect(await screen.findByRole('menuitem', { name: 'Offer (needs client approval)' })).toHaveAttribute('aria-disabled', 'true')
})
