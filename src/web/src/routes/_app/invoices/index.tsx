import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { InvoicesPage } from '@/features/invoices/InvoicesPage'

export const Route = createFileRoute('/_app/invoices/')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'invoices.view'),
  component: InvoicesPage,
})
