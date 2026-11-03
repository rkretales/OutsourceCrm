import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { useLoseDeal, useWinDeal, type Deal, type WinOutcome } from './api'

/** The win and lose actions for an open deal, and what winning it set in motion. */
export function DealOutcomes({ deal, win }: { deal: Deal; win: ReturnType<typeof useWinDeal> }) {
  const [confirmingWin, setConfirmingWin] = useState(false)
  const [losing, setLosing] = useState(false)

  return (
    <>
      {win.error && <Alert>{win.error.message}</Alert>}
      <div className="mt-4 flex flex-wrap gap-2">
        <Button variant="primary" onPress={() => setConfirmingWin(true)}>
          Mark as won
        </Button>
        <Button onPress={() => setLosing(true)}>Mark as lost</Button>
      </div>
      <ConfirmDialog
        title="Mark as won"
        isOpen={confirmingWin}
        onOpenChange={setConfirmingWin}
        confirmLabel="Mark as won"
        confirmVariant="primary"
        isPending={win.isPending}
        onConfirm={() => win.mutate(undefined, { onSettled: () => setConfirmingWin(false) })}
      >
        {whatWinningDoes(deal)} A won deal cannot be reopened.
      </ConfirmDialog>
      {losing && <LoseDialog deal={deal} onClose={() => setLosing(false)} />}
    </>
  )
}

function whatWinningDoes(deal: Deal) {
  const request = `recruitment gets a headcount request for ${deal.seats} ${deal.roleTitle}.`
  switch (deal.kind) {
    case 'NewClient':
      return `${deal.clientName} becomes a client, and ${request}`
    case 'Expansion':
      return `The deal closes and ${request}`
    case 'Renewal':
      return 'The deal closes. Change the contract’s end date to the renewed term.'
  }
}

/** Shown on a won deal's page right after winning it. */
export function WinOutcomeMessage({ outcome }: { outcome: WinOutcome }) {
  const request = outcome.headcountRequest
  if (!request) return null
  return (
    <div role="status" className="mb-6 rounded-md border border-ok/30 bg-ok-soft px-3 py-2 text-sm">
      Recruitment has a headcount request for {request.positions} {request.roleTitle} {request.positions === 1 ? 'position' : 'positions'}.{' '}
      {request.status === 'AwaitingContract'
        ? 'It waits for a contract with a rate for this role before anyone can be offered the job.'
        : 'It is open on the client’s current rate for the role.'}
    </div>
  )
}

const loseSchema = z.object({ reason: z.string().trim().min(1, 'Say why the deal was lost.').max(500) })

function LoseDialog({ deal, onClose }: { deal: Deal; onClose: () => void }) {
  const lose = useLoseDeal(deal.id)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ resolver: zodResolver(loseSchema), defaultValues: { reason: '' } })

  const submit = handleSubmit(async ({ reason }) => {
    setFailure(null)
    try {
      await lose.mutateAsync(reason)
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['reason'], setError) || null)
    }
  })

  return (
    <Dialog title="Mark as lost" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">The reason is kept with the deal, so the team can see why deals are lost.</p>
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="reason" label="Reason" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="danger" isDisabled={lose.isPending}>
            Mark as lost
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
