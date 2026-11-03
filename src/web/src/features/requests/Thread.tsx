import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useController, useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextAreaField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { CheckboxField } from '@/components/ui/CheckboxField'
import type { RequestDetail } from './api'

const dateTime = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })

/** A request's messages, oldest first. Internal notes are set apart so nobody mistakes them for what the client saw. */
export function Thread({ messages }: { messages: RequestDetail['messages'] }) {
  return (
    <ol aria-label="Messages" className="flex flex-col gap-3">
      {messages.map((m) => (
        <li key={m.id}>
          <article
            aria-label={`${m.authorName}, ${dateTime.format(new Date(m.at))}`}
            className={[
              'rounded-lg border p-4 text-sm',
              m.isInternalNote
                ? 'border-warn/40 bg-warn-soft'
                : m.fromCompany
                  ? 'border-line bg-surface'
                  : 'border-accent/20 bg-accent-soft',
            ].join(' ')}
          >
            <header className="mb-1.5 flex flex-wrap items-center gap-2 text-xs text-muted">
              <span className="font-medium text-ink">{m.authorName}</span>
              <span>{m.fromCompany ? 'Company' : 'Client'}</span>
              <time dateTime={m.at}>{dateTime.format(new Date(m.at))}</time>
              {m.isInternalNote && <Badge tone="warn">Internal note</Badge>}
            </header>
            <p className="whitespace-pre-wrap">{m.body}</p>
          </article>
        </li>
      ))}
    </ol>
  )
}

const schema = z.object({ body: z.string().trim().min(1, 'Write a message.').max(4000), internalNote: z.boolean() })

/** Writes a reply. <paramref name="allowInternal"/> adds the internal-note option, for the company side only. */
export function ReplyForm({
  allowInternal,
  onSend,
  isPending,
}: {
  allowInternal: boolean
  onSend: (body: string, internalNote: boolean) => Promise<void>
  isPending: boolean
}) {
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError, reset } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { body: '', internalNote: false },
  })
  const { field: internal } = useController({ control, name: 'internalNote' })

  const submit = handleSubmit(async ({ body, internalNote }) => {
    setFailure(null)
    try {
      await onSend(body, internalNote)
      reset()
    } catch (error) {
      setFailure(applyServerErrors(error, ['body'], setError) || null)
    }
  })

  return (
    <Form onSubmit={submit} validationBehavior="aria" className="mt-4 flex flex-col gap-3 rounded-lg border border-line bg-surface p-4">
      {failure && <Alert>{failure}</Alert>}
      <FormTextAreaField control={control} name="body" label="Reply" isRequired />
      <div className="flex flex-wrap items-center justify-between gap-3">
        {allowInternal ? (
          <CheckboxField label="Internal note (the client does not see it)" isSelected={internal.value} onChange={internal.onChange} />
        ) : (
          <span />
        )}
        <Button type="submit" variant="primary" isDisabled={isPending}>
          {internal.value ? 'Add note' : 'Send reply'}
        </Button>
      </div>
    </Form>
  )
}
