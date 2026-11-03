import { useMe } from './session'

/** Whether the signed-in user holds a permission. The API enforces the same check; this only hides what would be refused. */
export function useCan(permission: string): boolean {
  return useMe().permissions.includes(permission)
}
