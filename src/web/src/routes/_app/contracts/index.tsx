import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { requirePermission } from '@/features/auth/permissions'
import { ContractsPage } from '@/features/contracts/ContractsPage'

const searchSchema = z.object({ page: z.coerce.number().int().min(1).optional().catch(undefined) })

export const Route = createFileRoute('/_app/contracts/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'contracts.view'),
  component: function ContractsRoute() {
    const { page = 1 } = Route.useSearch()
    const navigate = Route.useNavigate()
    return <ContractsPage page={page} onPageChange={(next) => navigate({ search: { page: next > 1 ? next : undefined } })} />
  },
})
