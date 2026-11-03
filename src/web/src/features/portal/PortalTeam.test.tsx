import { render, screen, within } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

test('a client sees the people placed with them, and who is about to start', async () => {
  server.use(
    http.get('/api/me', () =>
      HttpResponse.json(
        signedInAs({
          kind: 'Portal',
          clientId: 'c2',
          client: { id: 'c2', name: 'Brightwater Logistics' },
          permissions: ['portal.team.view'],
        }),
      ),
    ),
    http.get('/api/portal/team', () =>
      HttpResponse.json([
        {
          deploymentId: 'd1',
          fullName: 'Maya Lindqvist',
          roleTitle: 'Support Agent',
          startDate: '2026-01-19',
          endDate: null,
          status: 'Active',
        },
        {
          deploymentId: 'd2',
          fullName: 'Jonah Reyes',
          roleTitle: 'Support Agent',
          startDate: '2026-11-17',
          endDate: null,
          status: 'Pending',
        },
      ]),
    ),
  )

  render(<App initialPath="/portal/team" />)

  const jonah = await screen.findByRole('row', { name: /Jonah Reyes/ })
  expect(within(jonah).getByText('Starting soon')).toBeInTheDocument()
  expect(within(screen.getByRole('row', { name: /Maya Lindqvist/ })).getByText('19 Jan 2026')).toBeInTheDocument()
})
