import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const draft = {
  id: 'i1',
  number: null,
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  contractId: 'k1',
  contractReference: 'MSA-2025-003',
  month: '2026-10',
  status: 'Draft',
  isOverdue: false,
  issuedOn: null,
  dueOn: null,
  paidOn: null,
  subtotal: 4585,
  taxRatePercent: 10,
  tax: 458.5,
  total: 5043.5,
  warnings: ['12 hours in 2026-10 are not approved yet and are not on this invoice.'],
  lines: [
    {
      id: 'l1',
      kind: 'Seat',
      description: 'Maya Lindqvist, Support Agent: 1 Oct to 31 Oct (31 of 31 days)',
      quantity: 31,
      unitPrice: 1850,
      amount: 1850,
    },
    { id: 'l2', kind: 'Hours', description: 'Jonah Reyes, QA Analyst: hours in October 2026', quantity: 40, unitPrice: 14.5, amount: 580 },
    { id: 'l3', kind: 'Manual', description: 'Laptop shipping', quantity: 1, unitPrice: 85, amount: 85 },
  ],
}

const listItem = (overrides: Record<string, unknown>) => ({
  id: 'i1',
  number: null,
  clientId: 'c2',
  clientName: 'Brightwater Logistics',
  month: '2026-10',
  status: 'Draft',
  isOverdue: false,
  total: 5043.5,
  dueOn: null,
  ...overrides,
})

function invoicesApi(permissions = ['invoices.view', 'invoices.manage', 'invoices.issue']) {
  const sent: { url: string; body: unknown }[] = []
  const record = async (request: Request, response: Response) => {
    sent.push({ url: new URL(request.url).pathname, body: await request.json().catch(() => null) })
    return response
  }
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions }))),
    http.get('/api/invoices', () =>
      HttpResponse.json({
        items: [
          listItem({}),
          listItem({ id: 'i2', number: 'INV-2026-0014', month: '2026-09', status: 'Issued', isOverdue: true, dueOn: '2026-10-30' }),
        ],
        page: 1,
        pageSize: 25,
        total: 2,
      }),
    ),
    http.get('/api/invoices/:id', () => HttpResponse.json(draft)),
    http.post('/api/invoice-runs', ({ request }) => record(request, HttpResponse.json({ month: '2026-10', drafts: ['i1'], removed: 0 }))),
    http.post('/api/invoices/:id/lines', ({ request }) => record(request, HttpResponse.json({ id: 'l9' }, { status: 201 }))),
    http.post('/api/invoices/:id/issue', ({ request }) =>
      record(request, HttpResponse.json({ number: 'INV-2026-0015', issuedOn: '2026-11-03', dueOn: '2026-12-03' })),
    ),
  )
  return { sent }
}

test('invoices show drafts and flag overdue ones', async () => {
  invoicesApi()

  render(<App initialPath="/invoices" />)

  const overdue = await screen.findByRole('row', { name: /INV-2026-0014/ })
  expect(within(overdue).getByText('Overdue')).toBeInTheDocument()
  expect(within(screen.getByRole('row', { name: /Draft/ })).getByText('$5,043.50')).toBeInTheDocument()
})

test('running a month creates its drafts', async () => {
  const { sent } = invoicesApi()
  const user = userEvent.setup()
  render(<App initialPath="/invoices" />)

  await user.click(await screen.findByRole('button', { name: 'Run invoices' }))
  const dialog = await screen.findByRole('dialog', { name: 'Run invoices' })
  await user.clear(within(dialog).getByLabelText('Month'))
  await user.type(within(dialog).getByLabelText('Month'), '2026-10')
  await user.click(within(dialog).getByRole('button', { name: 'Run' }))

  await waitFor(() => expect(sent).toContainEqual({ url: '/api/invoice-runs', body: { month: '2026-10' } }))
  expect(await screen.findByText(/1 draft ready/)).toBeInTheDocument()
})

test('a draft shows its lines, totals and warnings, and takes a manual line', async () => {
  const { sent } = invoicesApi()
  const user = userEvent.setup()
  render(<App initialPath="/invoices/i1" />)

  expect(await screen.findByText(/12 hours in 2026-10 are not approved yet/)).toBeInTheDocument()
  expect(screen.getByRole('row', { name: /Laptop shipping/ })).toBeInTheDocument()
  expect(screen.getByText('$5,043.50')).toBeInTheDocument()

  await user.click(screen.getByRole('button', { name: 'Add line' }))
  const dialog = await screen.findByRole('dialog', { name: 'Add line' })
  await user.type(within(dialog).getByLabelText('Description'), 'Onboarding workshop')
  await user.clear(within(dialog).getByLabelText('Quantity'))
  await user.type(within(dialog).getByLabelText('Quantity'), '1')
  await user.type(within(dialog).getByLabelText(/^Unit price/), '400')
  await user.click(within(dialog).getByRole('button', { name: 'Add line' }))

  await waitFor(() =>
    expect(sent).toContainEqual({
      url: '/api/invoices/i1/lines',
      body: { description: 'Onboarding workshop', quantity: 1, unitPrice: 400 },
    }),
  )
})

test('issuing asks first, because an issued invoice cannot change', async () => {
  const { sent } = invoicesApi()
  const user = userEvent.setup()
  render(<App initialPath="/invoices/i1" />)

  await user.click(await screen.findByRole('button', { name: 'Issue' }))
  const confirm = await screen.findByRole('alertdialog', { name: 'Issue invoice' })
  await user.click(within(confirm).getByRole('button', { name: 'Issue' }))

  await waitFor(() => expect(sent.some((s) => s.url === '/api/invoices/i1/issue')).toBe(true))
})

test('people who cannot issue do not see the issue button', async () => {
  invoicesApi(['invoices.view', 'invoices.manage'])

  render(<App initialPath="/invoices/i1" />)

  await screen.findByRole('row', { name: /Laptop shipping/ })
  expect(screen.queryByRole('button', { name: 'Issue' })).not.toBeInTheDocument()
})
