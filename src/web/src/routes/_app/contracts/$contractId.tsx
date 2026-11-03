import { createFileRoute } from '@tanstack/react-router'
import { requirePermission } from '@/features/auth/permissions'
import { contractQuery } from '@/features/contracts/api'
import { ContractPage } from '@/features/contracts/ContractPage'

export const Route = createFileRoute('/_app/contracts/$contractId')({
  beforeLoad: ({ context }) => requirePermission(context.queryClient, 'contracts.view'),
  loader: ({ context, params }) => context.queryClient.ensureQueryData(contractQuery(params.contractId)),
  component: function ContractRoute() {
    const { contractId } = Route.useParams()
    return <ContractPage contractId={contractId} />
  },
})
