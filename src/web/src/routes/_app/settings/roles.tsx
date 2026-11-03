import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_app/settings/roles')({
  component: RolesPage,
})

function RolesPage() {
  return <h1 className="text-xl font-semibold">Roles</h1>
}
