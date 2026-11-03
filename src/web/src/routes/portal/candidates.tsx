import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { PortalCandidatesPage } from '@/features/portal/PortalCandidatesPage'

export const Route = createFileRoute('/portal/candidates')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'portal.headcount.request', '/portal'),
  component: PortalCandidatesPage,
})
