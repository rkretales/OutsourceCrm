import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { FormCheckboxGroup } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { z } from 'zod'
import { teamOptionsQuery, useReplaceAccountTeam, type ClientDetail } from './api'

const schema = z.object({ userIds: z.array(z.string()) })

/** Picks the account team. The account manager is shown ticked and cannot be removed here. */
export function AccountTeamDialog({ client, onClose }: { client: ClientDetail; onClose: () => void }) {
  const { data: people = [] } = useQuery(teamOptionsQuery)
  const replace = useReplaceAccountTeam(client.id)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { userIds: client.accountTeam.map((p) => p.id) },
  })

  const submit = handleSubmit(async ({ userIds }) => {
    setFailure(null)
    try {
      await replace.mutateAsync(userIds)
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['userIds'], setError) || null)
    }
  })

  return (
    <Dialog title="Account team" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} className="flex flex-col gap-4">
        <p className="text-sm text-muted">People on the team can see this client even when their role is limited to assigned clients.</p>
        {failure && <Alert>{failure}</Alert>}
        <FormCheckboxGroup
          control={control}
          name="userIds"
          label="Team members"
          options={people.map((p) => ({
            value: p.id,
            label: p.displayName,
            description: p.id === client.accountManager.id ? 'Account manager' : p.email,
            isDisabled: p.id === client.accountManager.id,
          }))}
        />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={replace.isPending}>
            Save team
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
