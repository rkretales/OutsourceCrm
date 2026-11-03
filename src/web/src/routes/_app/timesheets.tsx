import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { TimesheetsPage } from '@/features/timesheets/TimesheetsPage'

export const Route = createFileRoute('/_app/timesheets')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'timesheets.view'),
  component: TimesheetsPage,
})
