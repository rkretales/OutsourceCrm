import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '@/api/client'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { RadioGroup } from '@/components/ui/RadioGroup'
import { useCan } from '@/features/auth/permissions'
import { healthTone } from '@/features/dashboards/api'
import type { ClientDetail } from './api'

/** The client's health, why, and a way to set it by hand for thirty days. */
export function HealthSection({ client }: { client: ClientDetail }) {
  const canManage = useCan('clients.manage')
  const [overriding, setOverriding] = useState(false)
  const { health } = client
  return (
    <section aria-labelledby="health-heading" className="rounded-lg border border-line bg-surface p-5">
      <div className="mb-3 flex items-center justify-between gap-2">
        <h2 id="health-heading" className="text-sm font-semibold">
          Health
        </h2>
        {canManage && (
          <Button size="sm" variant="quiet" onPress={() => setOverriding(true)}>
            Set by hand
          </Button>
        )}
      </div>
      <Badge tone={healthTone[health.colour]}>{health.colour}</Badge>
      {health.reasons.length === 0 ? (
        <p className="mt-2 text-sm text-muted">Nothing needs attention.</p>
      ) : (
        <ul className="mt-2 list-disc pl-5 text-sm">
          {health.reasons.map((r) => (
            <li key={r}>{r}</li>
          ))}
        </ul>
      )}
      {overriding && <OverrideDialog clientId={client.id} onClose={() => setOverriding(false)} />}
    </section>
  )
}

const schema = z.object({
  colour: z.enum(['Green', 'Amber', 'Red']),
  note: z.string().trim().min(1, 'Say why, for whoever looks next.').max(500),
})

function OverrideDialog({ clientId, onClose }: { clientId: string; onClose: () => void }) {
  const queryClient = useQueryClient()
  const save = useMutation({
    mutationFn: async (body: z.infer<typeof schema>) => {
      await api.POST('/api/clients/{id}/health-override', { params: { path: { id: clientId } }, body })
    },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: ['clients', clientId] }),
        queryClient.invalidateQueries({ queryKey: ['dashboards'] }),
      ]),
  })
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { colour: 'Amber' as const, note: '' },
  })
  const { field: colour } = useController({ control, name: 'colour' })

  const submit = handleSubmit(async (values) => {
    setFailure(null)
    try {
      await save.mutateAsync(values)
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['colour', 'note'], setError) || null)
    }
  })

  return (
    <Dialog title="Set health by hand" isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        <p className="text-sm text-muted">The colour you set lasts thirty days, then the usual rules take over again.</p>
        {failure && <Alert>{failure}</Alert>}
        <RadioGroup
          label="Colour"
          value={colour.value}
          onChange={colour.onChange}
          options={[
            { value: 'Green', label: 'Green' },
            { value: 'Amber', label: 'Amber' },
            { value: 'Red', label: 'Red' },
          ]}
        />
        <FormTextField control={control} name="note" label="Note" isRequired />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={save.isPending}>
            Save
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
