import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { staffMemberQuery } from '@/features/staff/api'
import { StaffMemberPage } from '@/features/staff/StaffMemberPage'

export const Route = createFileRoute('/_app/staff/$staffId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'staff.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(staffMemberQuery(params.staffId)),
  component: function StaffMemberRoute() {
    const { staffId } = Route.useParams()
    return <StaffMemberPage staffId={staffId} />
  },
})
