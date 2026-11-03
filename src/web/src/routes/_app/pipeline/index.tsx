import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { requirePermission } from '@/features/auth/permissions'
import { PipelinePage } from '@/features/pipeline/PipelinePage'

const searchSchema = z.object({
  view: z.enum(['board', 'list']).optional().catch(undefined),
  page: z.coerce.number().int().min(1).optional().catch(undefined),
})

export const Route = createFileRoute('/_app/pipeline/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'pipeline.view'),
  component: function PipelineRoute() {
    const { view = 'board', page = 1 } = Route.useSearch()
    const navigate = Route.useNavigate()
    return (
      <PipelinePage
        view={view}
        page={page}
        onChange={(next) =>
          navigate({
            search: { view: next.view === 'board' ? undefined : next.view, page: next.page > 1 ? next.page : undefined },
            replace: true,
          })
        }
      />
    )
  },
})
