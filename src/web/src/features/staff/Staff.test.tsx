import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const maya = {
  id: 's1',
  fullName: 'Maya Lindqvist',
  email: 'maya@harborpine.example',
  phone: null,
  hiredOn: '2026-01-12',
  monthlyCost: 950,
  placement: { deploymentId: 'd1', clientId: 'c2', clientName: 'Brightwater Logistics', roleTitle: 'Support Agent', status: 'Active' },
}

const deployment = {
  id: 'd1',
  staffMemberId: 's1',
  staffName: 'Maya Lindqvist',
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  roleTitle: 'Support Agent',
  startDate: '2026-01-19',
  endDate: null,
  status: 'Active',
  endReason: null,
}

function staffApi(permissions = ['staff.view', 'staff.manage', 'rates.view']) {
  const sent: { url: string; body: unknown }[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/staff', () =>
      HttpResponse.json({
        items: [permissions.includes('rates.view') ? maya : { ...maya, monthlyCost: null }],
        page: 1,
        pageSize: 25,
        total: 1,
      }),
    ),
    http.get('/api/staff/bench', () =>
      HttpResponse.json({
        items: [
          {
            staffMemberId: 's2',
            fullName: 'Jonah Reyes',
            email: 'jonah@harborpine.example',
            hiredOn: '2025-11-03',
            lastDeploymentEnded: '2026-10-14',
            daysOnBench: 20,
          },
        ],
        page: 1,
        pageSize: 25,
        total: 1,
      }),
    ),
    http.get('/api/staff/:id', () => HttpResponse.json(maya)),
    http.get('/api/deployments', () => HttpResponse.json({ items: [deployment], page: 1, pageSize: 25, total: 1 })),
    http.post('/api/deployments/:id/end', async ({ request }) => {
      sent.push({ url: new URL(request.url).pathname, body: await request.json() })
      return HttpResponse.json({ replacementRequestId: 'h9' })
    }),
  )
  return { sent }
}

test('staff are listed with where they work, and their cost for people who can see rates', async () => {
  staffApi()

  render(<App initialPath="/staff" />)

  const row = await screen.findByRole('row', { name: /Maya Lindqvist/ })
  expect(within(row).getByText(/Brightwater Logistics/)).toBeInTheDocument()
  expect(within(row).getByText('$950.00')).toBeInTheDocument()
})

test('people who cannot see rates do not get a cost column', async () => {
  staffApi(['staff.view'])

  render(<App initialPath="/staff" />)

  await screen.findByRole('row', { name: /Maya Lindqvist/ })
  expect(screen.queryByRole('columnheader', { name: 'Monthly cost' })).not.toBeInTheDocument()
})

test('the bench shows who is free and for how long', async () => {
  staffApi()

  render(<App initialPath="/staff/bench" />)

  const row = await screen.findByRole('row', { name: /Jonah Reyes/ })
  expect(within(row).getByText('20 days')).toBeInTheDocument()
})

test('ending a deployment asks for the last day and reason, and can ask for a replacement', async () => {
  const { sent } = staffApi()
  const user = userEvent.setup()
  render(<App initialPath="/staff/s1" />)

  const row = await screen.findByRole('row', { name: /Brightwater Logistics/ })
  await user.click(within(row).getByRole('button', { name: 'End deployment at Brightwater Logistics' }))
  const dialog = await screen.findByRole('dialog', { name: 'End deployment' })
  await user.type(within(dialog).getByLabelText('Last day'), '2026-12-31')
  await user.click(within(dialog).getByRole('button', { name: /Reason/ }))
  await user.click(await screen.findByRole('option', { name: 'Resigned' }))
  await user.click(within(dialog).getByRole('checkbox', { name: /replacement/ }))
  await user.click(within(dialog).getByRole('button', { name: 'End deployment' }))

  await waitFor(() =>
    expect(sent).toContainEqual({
      url: '/api/deployments/d1/end',
      body: { endDate: '2026-12-31', reason: 'Resigned', requestReplacement: true },
    }),
  )
})

test('someone on the bench is placed on a client’s current rate', async () => {
  const { sent } = staffApi(['staff.view', 'staff.manage', 'contracts.view'])
  server.use(
    http.get('/api/clients', () =>
      HttpResponse.json({
        items: [
          {
            id: 'c2',
            name: 'Brightwater Logistics',
            status: 'Active',
            industry: null,
            country: null,
            accountManager: { id: 'u', displayName: 'U', email: 'u@x' },
          },
        ],
        page: 1,
        pageSize: 100,
        total: 1,
      }),
    ),
    http.get('/api/contracts/current-rates', () =>
      HttpResponse.json([
        { rateLineId: 'r1', roleTitle: 'Support Agent', billingModel: 'PerSeatMonthly', contractReference: 'MSA-2025-003' },
      ]),
    ),
    http.post('/api/deployments', async ({ request }) => {
      sent.push({ url: new URL(request.url).pathname, body: await request.json() })
      return HttpResponse.json({ id: 'd9' }, { status: 201 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/staff/bench" />)

  const row = await screen.findByRole('row', { name: /Jonah Reyes/ })
  await user.click(within(row).getByRole('button', { name: 'Place Jonah Reyes' }))
  const dialog = await screen.findByRole('dialog', { name: 'Place Jonah Reyes' })
  await user.click(within(dialog).getByRole('button', { name: /Client/ }))
  await user.click(await screen.findByRole('option', { name: 'Brightwater Logistics' }))
  await user.click(within(dialog).getByRole('button', { name: /Role/ }))
  await user.click(await screen.findByRole('option', { name: /Support Agent/ }))
  await user.type(within(dialog).getByLabelText('Start date'), '2026-11-17')
  await user.click(within(dialog).getByRole('button', { name: 'Place' }))

  await waitFor(() =>
    expect(sent).toContainEqual({ url: '/api/deployments', body: { staffMemberId: 's2', rateLineId: 'r1', startDate: '2026-11-17' } }),
  )
})
