import { Link, createFileRoute } from '@tanstack/react-router'
import { useState, type FormEvent } from 'react'
import { Form } from 'react-aria-components'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { useAcceptInvitation } from '@/features/users/api'

export const Route = createFileRoute('/accept-invitation/$token')({
  component: AcceptInvitationPage,
})

function AcceptInvitationPage() {
  const { token } = Route.useParams()
  const accept = useAcceptInvitation()
  const [password, setPassword] = useState('')
  const [repeat, setRepeat] = useState('')
  const [mismatch, setMismatch] = useState(false)

  function submit(event: FormEvent) {
    event.preventDefault()
    setMismatch(password !== repeat)
    if (password === repeat) accept.mutate({ token, password })
  }

  const failure =
    accept.error instanceof ApiError && accept.error.status === 404
      ? 'This invitation has expired or was already used. Ask your administrator for a new one.'
      : accept.error
        ? accept.error.message
        : null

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
          <Form onSubmit={submit} className="flex flex-col gap-4">
            {failure && <Alert>{failure}</Alert>}
            <TextField
              label="New password"
              type="password"
              autoComplete="new-password"
              description="At least 12 characters."
              isRequired
              minLength={12}
              value={password}
              onChange={setPassword}
            />
            <TextField
              label="Repeat password"
              type="password"
              autoComplete="new-password"
              isRequired
              value={repeat}
              onChange={setRepeat}
              errorMessage={mismatch ? 'The passwords do not match.' : undefined}
            />
            <Button type="submit" variant="primary" isDisabled={accept.isPending}>
              Set password
            </Button>
          </Form>
        )}
      </div>
    </main>
  )
}
