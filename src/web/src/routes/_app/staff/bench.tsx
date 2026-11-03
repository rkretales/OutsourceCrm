import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { BenchPage } from '@/features/staff/BenchPage'

export const Route = createFileRoute('/_app/staff/bench')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'staff.view'),
  component: BenchPage,
})
