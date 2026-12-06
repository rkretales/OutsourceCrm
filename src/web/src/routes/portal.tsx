import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/auth/session'
import { AppShell, type NavSection } from '@/features/shell/AppShell'

const sections: NavSection[] = [
  {
    items: [
      { label: 'Home', to: '/portal' },
      { label: 'Your team', to: '/portal/team', permission: 'portal.team.view' },
      { label: 'Timesheets', to: '/portal/timesheets', permission: 'portal.timesheets.approve' },
      { label: 'Invoices', to: '/portal/invoices', permission: 'portal.invoices.view' },
      { label: 'Requests', to: '/portal/requests', permission: 'portal.requests.manage' },
    ],
  },
  {
    title: 'Hiring',
    items: [
      { label: 'Headcount requests', to: '/portal/headcount', permission: 'portal.headcount.request' },
      { label: 'Candidates', to: '/portal/candidates', permission: 'portal.headcount.request' },
    ],
  },
  { title: 'Administration', items: [{ label: 'Portal users', to: '/portal/users', permission: 'portal.users.manage' }] },
]

/** The client portal. Internal users are sent to the internal app. */
export const Route = createFileRoute('/portal')({
  beforeLoad: async ({ context }) => {
    const me = await context.queryClient.ensureQueryData(meQuery)
    if (!me) throw redirect({ to: '/sign-in' })
    if (me.kind !== 'Portal') throw redirect({ to: '/' })
  },
  component: () => (
    <AppShell navLabel="Portal" mode="portal" sections={sections}>
      <Outlet />
    </AppShell>
  ),
})
