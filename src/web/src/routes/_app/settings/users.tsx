import { createFileRoute } from '@tanstack/react-router'
import { UsersPage } from '@/features/users/UsersPage'

export const Route = createFileRoute('/_app/settings/users')({
  component: UsersPage,
})
