import { useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Form } from 'react-aria-components'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { CheckboxGroup } from '@/components/ui/CheckboxGroup'
import { Dialog } from '@/components/ui/Dialog'
import { RadioGroup } from '@/components/ui/RadioGroup'
import { TextField } from '@/components/ui/TextField'
import type { Role } from '@/features/users/api'
import { permissionsQuery, useChangeRole, useCreateRole } from './api'

type Kind = Role['kind']
type Scope = Role['dataScope']

/** Creates a role, or edits one when `role` is given. A role's kind is fixed once created. */
export function RoleDialog({ role, isOpen, onClose }: { role?: Role; isOpen: boolean; onClose: () => void }) {
  const { data: catalogue = [] } = useQuery(permissionsQuery)
  const create = useCreateRole()
  const change = useChangeRole()
  const [name, setName] = useState(role?.name ?? '')
  const [kind, setKind] = useState<Kind>(role?.kind ?? 'Internal')
  const [dataScope, setDataScope] = useState<Scope>(role?.dataScope ?? 'All')
  const [permissions, setPermissions] = useState<string[]>(role?.permissions ?? [])
  const mutation = role ? change : create

  function submit(event: FormEvent) {
    event.preventDefault()
    const done = { onSuccess: onClose }
    if (role) change.mutate({ id: role.id, name, dataScope, permissions }, done)
    else create.mutate({ name, kind, dataScope, permissions }, done)
  }

  const areas = Map.groupBy(
    catalogue.filter((p) => p.kind === kind),
    (p) => p.area,
  )
  const error = mutation.error instanceof ApiError ? mutation.error.message : mutation.error ? 'The role could not be saved.' : null

  return (
    <Dialog title={role ? `Edit ${role.name}` : 'New role'} isOpen={isOpen} onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} className="flex flex-col gap-5">
        {error && <Alert>{error}</Alert>}
        <TextField label="Name" isRequired value={name} onChange={setName} />
        {!role && (
          <RadioGroup
            label="Used by"
            value={kind}
            onChange={(value) => {
              setKind(value as Kind)
              setPermissions([])
            }}
            options={[
              { value: 'Internal', label: 'Internal users' },
              { value: 'Portal', label: 'Client portal users' },
            ]}
          />
        )}
        {kind === 'Internal' && (
          <RadioGroup
            label="Clients"
            value={dataScope}
            onChange={(value) => setDataScope(value as Scope)}
            options={[
              { value: 'All', label: 'All clients' },
              { value: 'Assigned', label: 'Assigned clients', description: 'Only clients whose account team includes the user.' },
            ]}
          />
        )}
        <fieldset className="flex flex-col gap-4">
          <legend className="mb-2 text-sm font-medium">Permissions</legend>
          {[...areas].map(([area, items]) => (
            <CheckboxGroup
              key={area}
              label={area}
              value={permissions.filter((p) => items.some((i) => i.name === p))}
              onChange={(selected) =>
                setPermissions([...permissions.filter((p) => !items.some((i) => i.name === p)), ...selected])
              }
              options={items.map((p) => ({ value: p.name, label: p.name, description: p.description }))}
            />
          ))}
        </fieldset>
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={mutation.isPending}>
            {role ? 'Save role' : 'Create role'}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
