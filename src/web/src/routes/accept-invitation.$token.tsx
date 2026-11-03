import { zodResolver } from '@hookform/resolvers/zod'
import { Link, createFileRoute } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { ApiError } from '@/api/client'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { useAcceptInvitation } from '@/features/users/api'

export const Route = createFileRoute('/accept-invitation/$token')({
  component: AcceptInvitationPage,
})

// Matches the API's policy: length over composition rules.
const minimumLength = 12

const schema = z
  .object({
    password: z.string().min(minimumLength, `Use at least ${minimumLength} characters.`),
    repeat: z.string(),
  })
  .refine((values) => values.password === values.repeat, { path: ['repeat'], message: 'The passwords do not match.' })

function AcceptInvitationPage() {
  const { token } = Route.useParams()
  const accept = useAcceptInvitation()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { password: '', repeat: '' },
  })

  const submit = handleSubmit(async ({ password }) => {
    setFailure(null)
    try {
      await accept.mutateAsync({ token, password })
    } catch (error) {
      setFailure(
        error instanceof ApiError && error.status === 404
          ? 'This invitation has expired or was already used. Ask your administrator for a new one.'
          : applyServerErrors(error, ['password'], setError) || null,
      )
    }
  })

  return (
    <main className="flex min-h-screen items-center justify-center px-4">
      <div className="w-full max-w-sm rounded-lg border border-line bg-surface p-6">
        <h1 className="mb-5 text-lg font-semibold">Set your password</h1>
        {accept.isSuccess ? (
          <p className="text-sm">
            Your password is set.{' '}
            <Link to="/sign-in" className="font-medium text-accent underline">
              Sign in
            </Link>
          </p>
        ) : (
          <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
            {failure && <Alert>{failure}</Alert>}
            <FormTextField
              control={control}
              name="password"
              label="New password"
              type="password"
              autoComplete="new-password"
              description={`At least ${minimumLength} characters.`}
              isRequired
            />
            <FormTextField control={control} name="repeat" label="Repeat password" type="password" autoComplete="new-password" isRequired />
            <Button type="submit" variant="primary" isDisabled={accept.isPending}>
              Set password
            </Button>
          </Form>
        )}
      </div>
    </main>
  )
}
