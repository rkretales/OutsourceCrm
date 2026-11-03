import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const portalUser = signedInAs({
  kind: 'Portal',
  clientId: 'c2',
  client: { id: 'c2', name: 'Brightwater Logistics' },
  permissions: ['portal.headcount.request'],
})

function portalApi() {
  const sent: { url: string; body: unknown }[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(portalUser)),
    http.get('/api/portal/headcount-requests', () =>
      HttpResponse.json({
        items: [
          {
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
          },
        ],
        page: 1,
        pageSize: 25,
        total: 1,
      }),
    ),
    http.get('/api/portal/candidates', () =>
      HttpResponse.json({
        items: [
          {
            applicationId: 'a1',
            headcountRequestId: 'h1',
            roleTitle: 'Support Agent',
            candidateName: 'Maya Lindqvist',
            candidateHeadline: 'Support lead, 6 years',
            stage: 'SubmittedToClient',
            clientApproved: false,
            reason: null,
            stageChangedAt: '2026-10-02T09:00:00Z',
          },
        ],
        page: 1,
        pageSize: 25,
        total: 1,
      }),
    ),
    http.post('/api/portal/headcount-requests', async ({ request }) => {
      sent.push({ url: new URL(request.url).pathname, body: await request.json() })
      return HttpResponse.json({ id: 'h2', status: 'Open' }, { status: 201 })
    }),
    http.post('/api/portal/applications/:id/:action', ({ request }) => {
      sent.push({ url: new URL(request.url).pathname, body: null })
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return { sent }
}

test('a client asks for staff from the portal', async () => {
  const { sent } = portalApi()
  const user = userEvent.setup()
  render(<App initialPath="/portal/headcount" />)

  expect(await screen.findByRole('row', { name: /Support Agent/ })).toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Ask for staff' }))
  const dialog = await screen.findByRole('dialog', { name: 'Ask for staff' })
  await user.type(within(dialog).getByLabelText('Role'), 'QA Analyst')
  await user.type(within(dialog).getByLabelText('How many people'), '2')
  await user.click(within(dialog).getByRole('button', { name: 'Send request' }))

  await waitFor(() =>
    expect(sent).toContainEqual({ url: '/api/portal/headcount-requests', body: { roleTitle: 'QA Analyst', positions: 2 } }),
  )
})

test('a client approves a candidate submitted to them', async () => {
  const { sent } = portalApi()
  const user = userEvent.setup()
  render(<App initialPath="/portal/candidates" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  await user.click(within(row).getByRole('button', { name: 'Approve Maya Lindqvist' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/portal/applications/a1/approve', body: null }))
})

test('declining a candidate asks first, since it cannot be undone', async () => {
  const { sent } = portalApi()
  const user = userEvent.setup()
  render(<App initialPath="/portal/candidates" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  await user.click(within(row).getByRole('button', { name: 'Decline Maya Lindqvist' }))
  const confirm = await screen.findByRole('alertdialog', { name: 'Decline candidate' })
  await user.click(within(confirm).getByRole('button', { name: 'Decline' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/portal/applications/a1/decline', body: null }))
})
