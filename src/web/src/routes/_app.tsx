import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery, useMe } from '@/features/auth/session'

/** Everything behind sign-in renders inside this layout. */
export const Route = createFileRoute('/_app')({
  beforeLoad: async ({ context }) => {
    if (!(await context.queryClient.ensureQueryData(meQuery))) throw redirect({ to: '/sign-in' })
  },
  component: AppLayout,
})

function AppLayout() {
  const me = useMe()
  return (
    <div className="min-h-screen">
      <header className="flex h-14 items-center justify-between border-b border-line bg-surface px-6">
        <span className="font-semibold">{me.company.name}</span>
        <span className="text-muted">{me.displayName}</span>
      </header>
      <main className="p-6">
        <Outlet />
      </main>
    </div>
  )
}
