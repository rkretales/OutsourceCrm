import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm, type Control } from 'react-hook-form'
import { z } from 'zod'
import { FormRadioGroup, FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { CheckboxGroup } from '@/components/ui/CheckboxGroup'
import { Dialog } from '@/components/ui/Dialog'
import { RadioGroup } from '@/components/ui/RadioGroup'
import type { Role } from '@/features/users/api'
import { permissionsQuery, useChangeRole, useCreateRole, type Permission } from './api'

const schema = z.object({
  name: z.string().trim().min(1, 'Enter a name.').max(100),
  kind: z.enum(['Internal', 'Portal']),
  dataScope: z.enum(['All', 'Assigned']),
  permissions: z.array(z.string()),
})

type Values = z.infer<typeof schema>

/** Creates a role, or edits one when `role` is given. A role's kind is fixed once created. */
export function RoleDialog({ role, onClose }: { role?: Role; onClose: () => void }) {
  const { data: catalogue = [] } = useQuery(permissionsQuery)
  const create = useCreateRole()
  const change = useChangeRole()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError, setValue } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: role?.name ?? '',
      kind: role?.kind ?? 'Internal',
      dataScope: role?.dataScope ?? 'All',
      permissions: role?.permissions ?? [],
    },
  })
  const { field: kindField } = useController({ control, name: 'kind' })
  const kind = kindField.value

  const submit = handleSubmit(async ({ name, kind, dataScope, permissions }) => {
    setFailure(null)
    try {
      if (role) await change.mutateAsync({ id: role.id, name, dataScope, permissions })
      else await create.mutateAsync({ name, kind, dataScope, permissions })
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['name', 'permissions'], setError) || null)
    }
  })

  return (
    <Dialog title={role ? `Edit ${role.name}` : 'New role'} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-5">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="name" label="Name" isRequired />
        {!role && (
          <RadioGroup
            label="Used by"
            value={kind}
            onChange={(value) => {
              kindField.onChange(value)
              // Permissions belong to one kind of user, so switching kind starts the selection again.
              setValue('permissions', [])
            }}
            options={[
              { value: 'Internal', label: 'Internal users' },
              { value: 'Portal', label: 'Client portal users' },
            ]}
          />
        )}
        {kind === 'Internal' && (
          <FormRadioGroup
            control={control}
            name="dataScope"
            label="Clients"
            options={[
              { value: 'All', label: 'All clients' },
              { value: 'Assigned', label: 'Assigned clients', description: 'Only clients whose account team includes the user.' },
            ]}
          />
        )}
        <PermissionPicker control={control} catalogue={catalogue.filter((p) => p.kind === kind)} />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={create.isPending || change.isPending}>
            {role ? 'Save role' : 'Create role'}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}

/** One checkbox group per area, all writing to the single `permissions` field. */
function PermissionPicker({ control, catalogue }: { control: Control<Values>; catalogue: Permission[] }) {
  const { field } = useController({ control, name: 'permissions' })
  const areas = Map.groupBy(catalogue, (p) => p.area)
  return (
    <fieldset className="flex flex-col gap-4">
      <legend className="mb-2 text-sm font-medium">Permissions</legend>
      {[...areas].map(([area, items]) => {
        const inArea = (name: string) => items.some((i) => i.name === name)
        return (
          <CheckboxGroup
            key={area}
            label={area}
            value={field.value.filter(inArea)}
            onChange={(selected) => field.onChange([...field.value.filter((p) => !inArea(p)), ...selected])}
            options={items.map((p) => ({ value: p.name, label: p.name, description: p.description }))}
          />
        )
      })}
    </fieldset>
  )
}
