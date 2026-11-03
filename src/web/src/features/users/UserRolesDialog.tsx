import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { applyServerErrors } from '@/components/form/serverErrors'
import { FormCheckboxGroup } from '@/components/form/fields'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { rolesQuery, useChangeUser, type User } from './api'

export function UserRolesDialog({ user, onClose }: { user: User; onClose: () => void }) {
  const { data: roles = [] } = useQuery(rolesQuery)
  const changeUser = useChangeUser()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({ defaultValues: { roleIds: user.roles.map((r) => r.id) } })

  const submit = handleSubmit(async ({ roleIds }) => {
    setFailure(null)
    try {
      await changeUser.mutateAsync({ id: user.id, roleIds })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['roleIds'], setError) || null)
    }
  })

  return (
    <Dialog title={`Roles for ${user.displayName}`} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormCheckboxGroup
          control={control}
          name="roleIds"
          label="Roles"
          options={roles.filter((r) => r.kind === user.kind).map((r) => ({ value: r.id, label: r.name }))}
        />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={changeUser.isPending}>
            Save roles
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
