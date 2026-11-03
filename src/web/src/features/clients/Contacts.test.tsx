import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import type { Contact } from '@/features/clients/api'
import { server, signedInAs } from '@/test/server'

const priya = { id: 'u-priya', displayName: 'Priya Natarajan', email: 'accounts@harborpine.demo' }

function clientWithContacts() {
  const contacts: Contact[] = [
    { id: 'k1', name: 'Rosa Field', email: 'rosa@brightwater.example', phone: null, jobTitle: 'Operations Director', isPrimary: true },
    { id: 'k2', name: 'Ken Ito', email: null, phone: '+61 2 5550 1234', jobTitle: null, isPrimary: false },
  ]
  const added: unknown[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions: ['clients.view', 'clients.manage'] }))),
    http.get('/api/clients/c2', () =>
      HttpResponse.json({
        id: 'c2',
        name: 'Brightwater Logistics',
        status: 'Active',
        industry: null,
        country: 'AU',
        website: null,
        createdAt: '2026-01-05T00:00:00Z',
        health: { colour: 'Green', reasons: [], isOverridden: false },
        accountManager: priya,
        accountTeam: [priya],
      }),
    ),
    http.get('/api/clients/c2/contacts', () => HttpResponse.json(contacts)),
    http.post('/api/clients/c2/contacts', async ({ request }) => {
      const body = (await request.json()) as { name: string }
      added.push(body)
      const contact = { id: 'k3', email: null, phone: null, jobTitle: null, isPrimary: false, ...body }
      contacts.push(contact)
      return HttpResponse.json(contact, { status: 201 })
    }),
  )
  return added
}

test('the client page lists contacts and marks the primary one', async () => {
  clientWithContacts()

  render(<App initialPath="/clients/c2" />)

  const list = await screen.findByRole('list', { name: 'Contacts' })
  const rosa = within(list).getByText('Rosa Field').closest('li')!
  expect(within(rosa).getByText('Primary')).toBeInTheDocument()
  expect(within(rosa).getByText('Operations Director')).toBeInTheDocument()
  expect(within(list).getByText('Ken Ito')).toBeInTheDocument()
})

test('a contact can be added', async () => {
  const added = clientWithContacts()
  const user = userEvent.setup()
  render(<App initialPath="/clients/c2" />)

  await user.click(await screen.findByRole('button', { name: 'Add contact' }))
  const dialog = await screen.findByRole('dialog', { name: 'Add contact' })
  await user.type(within(dialog).getByLabelText('Name'), 'Mei Chen')
  await user.type(within(dialog).getByLabelText('Job title'), 'Finance Manager')
  await user.click(within(dialog).getByRole('button', { name: 'Add contact' }))

  expect(await within(await screen.findByRole('list', { name: 'Contacts' })).findByText('Mei Chen')).toBeInTheDocument()
  expect(added[0]).toMatchObject({ name: 'Mei Chen', jobTitle: 'Finance Manager', isPrimary: false })
})

test('a contact can be edited and removed', async () => {
  clientWithContacts()
  const requests: { method: string; body?: unknown }[] = []
  server.use(
    http.patch('/api/contacts/:id', async ({ request }) => {
      requests.push({ method: 'PATCH', body: await request.json() })
      return new HttpResponse(null, { status: 204 })
    }),
    http.delete('/api/contacts/:id', () => {
      requests.push({ method: 'DELETE' })
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c2" />)

  await user.click(await screen.findByRole('button', { name: 'Edit Ken Ito' }))
  const dialog = await screen.findByRole('dialog', { name: 'Edit contact' })
  await user.type(within(dialog).getByLabelText('Job title'), 'Finance Manager')
  await user.click(within(dialog).getByRole('button', { name: 'Save contact' }))
  await waitFor(() => expect(requests[0]).toMatchObject({ method: 'PATCH', body: { name: 'Ken Ito', jobTitle: 'Finance Manager' } }))

  await user.click(await screen.findByRole('button', { name: 'Remove Ken Ito' }))
  await user.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Remove' }))
  await waitFor(() => expect(requests).toContainEqual({ method: 'DELETE' }))
})
