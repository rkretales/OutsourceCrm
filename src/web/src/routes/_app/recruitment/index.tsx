import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { requirePermission } from '@/features/auth/permissions'
import { RequestsPage } from '@/features/recruitment/RequestsPage'

const searchSchema = z.object({ page: z.coerce.number().int().min(1).optional().catch(undefined) })

export const Route = createFileRoute('/_app/recruitment/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'recruitment.view'),
  component: function RequestsRoute() {
    const { page = 1 } = Route.useSearch()
    const navigate = Route.useNavigate()
    return <RequestsPage page={page} onPageChange={(next) => navigate({ search: { page: next > 1 ? next : undefined } })} />
  },
})
