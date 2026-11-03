import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { CandidatesPage } from '@/features/recruitment/CandidatesPage'

export const Route = createFileRoute('/_app/recruitment/candidates')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'recruitment.view'),
  component: CandidatesPage,
})
