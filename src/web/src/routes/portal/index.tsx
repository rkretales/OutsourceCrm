import { createFileRoute } from '@tanstack/react-router'
import { PortalHomePage } from '@/features/portal/PortalHomePage'

export const Route = createFileRoute('/portal/')({
  component: PortalHomePage,
})
