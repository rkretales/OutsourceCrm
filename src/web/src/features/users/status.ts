import type { BadgeTone } from '@/components/ui/Badge'
import type { components } from '@/api/schema'

export const userStatusTone: Record<components['schemas']['UserStatus'], BadgeTone> = {
  Active: 'ok',
  Invited: 'accent',
  Deactivated: 'neutral',
}
