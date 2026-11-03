import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { requirePermission } from '@/features/auth/permissions'
import { ContractsPage } from '@/features/contracts/ContractsPage'

const searchSchema = z.object({
  page: z.coerce.number().int().min(1).optional().catch(undefined),
  window: z
    .union([z.literal(30), z.literal(60), z.literal(90)])
    .optional()
    .catch(undefined),
})

export const Route = createFileRoute('/_app/contracts/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'contracts.view'),
  component: function ContractsRoute() {
    const { page = 1, window = 90 } = Route.useSearch()
    const navigate = Route.useNavigate()
    return (
      <ContractsPage
        page={page}
        window={window}
        onChange={(next) =>
          navigate({
            search: { page: next.page > 1 ? next.page : undefined, window: next.window !== 90 ? next.window : undefined },
            replace: true,
          })
        }
      />
    )
  },
})
