import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalHeadcountPage } from '@/features/portal/PortalHeadcountPage'

export const Route = createFileRoute('/portal/headcount')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.headcount.request', '/portal'),
  component: PortalHeadcountPage,
})
