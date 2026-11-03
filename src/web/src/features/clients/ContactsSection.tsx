import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { CheckboxField } from '@/components/ui/CheckboxField'
import { ConfirmDialog, Dialog } from '@/components/ui/Dialog'
import { useCan } from '@/features/auth/permissions'
import { contactsQuery, useAddContact, useChangeContact, useRemoveContact, type Contact } from './api'

export function ContactsSection({ clientId }: { clientId: string }) {
  const { data: contacts = [], isPending } = useQuery(contactsQuery(clientId))
  const canManage = useCan('clients.manage')
  const remove = useRemoveContact(clientId)
  const [editing, setEditing] = useState<Contact | 'new' | null>(null)
  const [removing, setRemoving] = useState<Contact | null>(null)

  return (
    <section aria-labelledby="contacts-heading" className="rounded-lg border border-line bg-surface p-5">
      <div className="mb-3 flex items-center justify-between">
        <h2 id="contacts-heading" className="text-sm font-semibold">
          Contacts
        </h2>
        {canManage && (
          <Button size="sm" variant="quiet" onPress={() => setEditing('new')}>
            Add contact
          </Button>
        )}
      </div>
      {isPending ? (
        <p className="text-sm text-muted">Loading contacts…</p>
      ) : contacts.length === 0 ? (
        <p className="text-sm text-muted">No contacts yet.</p>
      ) : (
        <ul aria-label="Contacts" className="divide-y divide-line text-sm">
          {contacts.map((contact) => (
            <li key={contact.id} className="flex items-start justify-between gap-3 py-2.5">
              <span>
                <span className="block font-medium">{contact.name}</span>
                {contact.jobTitle && <span className="block text-muted">{contact.jobTitle}</span>}
                <span className="block text-xs text-muted">{[contact.email, contact.phone].filter(Boolean).join(' · ')}</span>
              </span>
              <span className="flex items-center gap-1">
                {contact.isPrimary && <Badge tone="accent">Primary</Badge>}
                {canManage && (
                  <>
                    <Button size="sm" variant="quiet" aria-label={`Edit ${contact.name}`} onPress={() => setEditing(contact)}>
                      Edit
                    </Button>
                    <Button size="sm" variant="quiet" aria-label={`Remove ${contact.name}`} onPress={() => setRemoving(contact)}>
                      Remove
                    </Button>
                  </>
                )}
              </span>
            </li>
          ))}
        </ul>
      )}
      {editing && (
        <ContactDialog
          key={editing === 'new' ? 'new' : editing.id}
          clientId={clientId}
          contact={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
      <ConfirmDialog
        title="Remove contact"
        isOpen={removing !== null}
        onOpenChange={(open) => !open && setRemoving(null)}
        confirmLabel="Remove"
        isPending={remove.isPending}
        onConfirm={() => removing && remove.mutate(removing.id, { onSettled: () => setRemoving(null) })}
      >
        Remove {removing?.name} from this client’s contacts?
      </ConfirmDialog>
    </section>
  )
}

const schema = z.object({
  name: z.string().trim().min(1, 'Enter a name.').max(200),
  jobTitle: z.string().max(100),
  email: z.union([z.literal(''), z.email('Enter an email address, or leave it empty.')]),
  phone: z.string().max(50),
  isPrimary: z.boolean(),
})

/** Adds a contact, or edits one when `contact` is given. */
function ContactDialog({ clientId, contact, onClose }: { clientId: string; contact?: Contact; onClose: () => void }) {
  const add = useAddContact(clientId)
  const change = useChangeContact(clientId)
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: {
      name: contact?.name ?? '',
      jobTitle: contact?.jobTitle ?? '',
      email: contact?.email ?? '',
      phone: contact?.phone ?? '',
      isPrimary: contact?.isPrimary ?? false,
    },
  })
  const { field: primary } = useController({ control, name: 'isPrimary' })

  const submit = handleSubmit(async ({ name, jobTitle, email, phone, isPrimary }) => {
    setFailure(null)
    const details = { name, jobTitle: jobTitle || null, email: email || null, phone: phone || null, isPrimary }
    try {
      if (contact) await change.mutateAsync({ id: contact.id, ...details })
      else await add.mutateAsync(details)
      onClose()
    } catch (error) {
      setFailure(applyServerErrors(error, ['name', 'jobTitle', 'email', 'phone'], setError) || null)
    }
  })

  return (
    <Dialog title={contact ? 'Edit contact' : 'Add contact'} isOpen onOpenChange={(open) => !open && onClose()}>
      <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
        {failure && <Alert>{failure}</Alert>}
        <FormTextField control={control} name="name" label="Name" isRequired />
        <FormTextField control={control} name="jobTitle" label="Job title" />
        <div className="grid grid-cols-2 gap-4">
          <FormTextField control={control} name="email" label="Email" type="email" />
          <FormTextField control={control} name="phone" label="Phone" type="tel" />
        </div>
        <CheckboxField label="Primary contact for this client" isSelected={primary.value} onChange={primary.onChange} />
        <div className="flex justify-end gap-2">
          <Button onPress={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" isDisabled={add.isPending || change.isPending}>
            {contact ? 'Save contact' : 'Add contact'}
          </Button>
        </div>
      </Form>
    </Dialog>
  )
}
