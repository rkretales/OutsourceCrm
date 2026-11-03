import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/auth/session'
import { AppShell, type NavSection } from '@/features/shell/AppShell'

const sections: NavSection[] = [
  { items: [{ label: 'Home', to: '/portal' }] },
  { title: 'Your company', items: [{ label: 'Colleagues', to: '/portal/colleagues', permission: 'portal.users.manage' }] },
]

/** The client portal. Internal users are sent to the internal app. */
export const Route = createFileRoute('/portal')({
  beforeLoad: async ({ context }) => {
    const me = await context.queryClient.ensureQueryData(meQuery)
    if (!me) throw redirect({ to: '/sign-in' })
    if (me.kind !== 'Portal') throw redirect({ to: '/' })
  },
  component: () => (
    <AppShell navLabel="Portal" sections={sections}>
      <Outlet />
    </AppShell>
  ),
})
