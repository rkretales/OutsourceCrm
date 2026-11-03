import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { requirePermission } from '@/features/auth/permissions'
import { ClientsPage } from '@/features/clients/ClientsPage'

// The list's search and page live in the address, so a filtered list can be bookmarked, shared, and returned to with Back.
const searchSchema = z.object({
  search: z.string().optional().catch(undefined),
  page: z.coerce.number().int().min(1).optional().catch(undefined),
})

export const Route = createFileRoute('/_app/clients/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'clients.view'),
  component: function ClientsRoute() {
    const { search = '', page = 1 } = Route.useSearch()
    const navigate = Route.useNavigate()
    return (
      <ClientsPage
        search={search}
        page={page}
        onChange={(next) =>
          navigate({ search: { search: next.search || undefined, page: next.page > 1 ? next.page : undefined }, replace: true })
        }
      />
    )
  },
})
