import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { StaffPage } from '@/features/staff/StaffPage'

export const Route = createFileRoute('/_app/staff/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'staff.view'),
  component: StaffPage,
})
