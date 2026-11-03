import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import type { InvitedUser } from './api'

/** The one-time link an admin passes on to the invitee (the system does not send email). */
export function InvitationLink({ invitation, onDone }: { invitation: InvitedUser; onDone: () => void }) {
  return (
    <div className="flex flex-col gap-4">
      <p className="text-sm">
        Send this link to {invitation.email}. It works once and expires on {new Date(invitation.expiresAt).toLocaleDateString()}.
      </p>
      <TextField label="Invitation link" value={invitation.invitationLink} isReadOnly />
      <div className="flex justify-end gap-2">
        <Button onPress={() => void navigator.clipboard?.writeText(invitation.invitationLink)}>Copy link</Button>
        <Button variant="primary" onPress={onDone}>
          Done
        </Button>
      </div>
    </div>
  )
}
