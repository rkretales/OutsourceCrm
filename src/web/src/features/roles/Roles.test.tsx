import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const catalogue = [
  { name: 'clients.view', area: 'Clients', kind: 'Internal', description: 'See clients.' },
  { name: 'invoices.view', area: 'Invoices', kind: 'Internal', description: 'See invoices.' },
  { name: 'invoices.issue', area: 'Invoices', kind: 'Internal', description: 'Issue invoices.' },
  { name: 'portal.team.view', area: 'Portal', kind: 'Portal', description: 'See the team.' },
]

function rolesApi() {
  const roles = [
    { id: 'r-owner', name: 'Owner', kind: 'Internal', dataScope: 'All', isLocked: true, permissions: ['clients.view'], userCount: 1 },
    {
      id: 'r-support',
      name: 'Support Agent',
      kind: 'Internal',
      dataScope: 'Assigned',
      isLocked: false,
      permissions: ['clients.view'],
      userCount: 0,
    },
  ]
  const sent: { method: string; body?: unknown }[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions: ['admin.roles'] }))),
    http.get('/api/permissions', () => HttpResponse.json(catalogue)),
    http.get('/api/roles', () => HttpResponse.json(roles)),
    http.post('/api/roles', async ({ request }) => {
      const body = (await request.json()) as { name: string; kind: string; dataScope: string; permissions: string[] }
      sent.push({ method: 'POST', body })
      const role = { id: 'r-new', ...body, isLocked: false, userCount: 0 }
      roles.push(role)
      return HttpResponse.json(role, { status: 201 })
    }),
    http.delete('/api/roles/:id', ({ params }) => {
      sent.push({ method: 'DELETE' })
      roles.splice(
        roles.findIndex((r) => r.id === params.id),
        1,
      )
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return sent
}

test('lists roles and marks Owner as locked', async () => {
  rolesApi()

  render(<App initialPath="/settings/roles" />)

  const owner = await screen.findByRole('row', { name: /Owner/ })
  expect(within(owner).getByText('Locked')).toBeInTheDocument()
  expect(within(owner).queryByRole('button', { name: /Edit/ })).not.toBeInTheDocument()
  expect(within(screen.getByRole('row', { name: /Support Agent/ })).getByText('Assigned clients')).toBeInTheDocument()
})

test('creates a role from permissions grouped by area', async () => {
  const sent = rolesApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/roles" />)

  await user.click(await screen.findByRole('button', { name: 'New role' }))
  const dialog = await screen.findByRole('dialog', { name: 'New role' })
  await user.type(within(dialog).getByLabelText('Name'), 'Billing Clerk')
  await user.click(within(dialog).getByRole('radio', { name: /^Assigned clients/ }))
  const invoices = within(dialog).getByRole('group', { name: 'Invoices' })
  await user.click(within(invoices).getByRole('checkbox', { name: /invoices.view/ }))
  expect(within(dialog).queryByRole('checkbox', { name: /portal.team.view/ })).not.toBeInTheDocument()
  await user.click(within(dialog).getByRole('button', { name: 'Create role' }))

  expect(await screen.findByRole('row', { name: /Billing Clerk/ })).toBeInTheDocument()
  expect(sent[0]).toEqual({
    method: 'POST',
    body: { name: 'Billing Clerk', kind: 'Internal', dataScope: 'Assigned', permissions: ['invoices.view'] },
  })
})

test('an unused role can be deleted after confirming', async () => {
  const sent = rolesApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/roles" />)

  const row = await screen.findByRole('row', { name: /Support Agent/ })
  await user.click(within(row).getByRole('button', { name: 'Delete Support Agent' }))
  await user.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Delete' }))

  await screen.findByRole('row', { name: /Owner/ })
  expect(screen.queryByRole('row', { name: /Support Agent/ })).not.toBeInTheDocument()
  expect(sent).toContainEqual({ method: 'DELETE' })
})
