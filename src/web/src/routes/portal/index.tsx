import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/portal/')({
  component: PortalHome,
})

function PortalHome() {
  return <h1 className="text-xl font-semibold">Home</h1>
}
