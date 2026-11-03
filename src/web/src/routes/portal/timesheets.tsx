import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalTimesheetsPage } from '@/features/portal/PortalTimesheetsPage'

export const Route = createFileRoute('/portal/timesheets')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.timesheets.approve', '/portal'),
  component: PortalTimesheetsPage,
})
