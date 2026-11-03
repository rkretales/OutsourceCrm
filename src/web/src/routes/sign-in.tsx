import { createFileRoute, redirect, useNavigate } from '@tanstack/react-router'
import { useState, type FormEvent } from 'react'
import { Form } from 'react-aria-components'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { meQuery, useSignIn } from '@/features/auth/session'

export const Route = createFileRoute('/sign-in')({
  beforeLoad: async ({ context }) => {
    if (await context.queryClient.ensureQueryData(meQuery)) throw redirect({ to: '/' })
  },
  component: SignInPage,
})

function SignInPage() {
  const navigate = useNavigate()
  const signIn = useSignIn()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  async function submit(event: FormEvent) {
    event.preventDefault()
    await signIn.mutateAsync({ email, password }).then(
      () => navigate({ to: '/' }),
      () => setPassword(''),
    )
  }

  const failure = signIn.error instanceof ApiError ? signIn.error.message : signIn.error ? 'Sign-in is unavailable right now.' : null

  return (
    <main className="flex min-h-screen items-center justify-center px-4">
      <div className="w-full max-w-sm">
        <p className="mb-6 text-sm font-semibold tracking-wide text-muted">Outsource Company CRM</p>
        <div className="rounded-lg border border-line bg-surface p-6">
          <h1 className="mb-5 text-lg font-semibold">Sign in</h1>
          <Form onSubmit={submit} className="flex flex-col gap-4">
            {failure && <Alert>{failure}</Alert>}
            <TextField label="Email" type="email" name="email" autoComplete="username" isRequired value={email} onChange={setEmail} />
            <TextField
              label="Password"
              type="password"
              name="password"
              autoComplete="current-password"
              isRequired
              value={password}
              onChange={setPassword}
            />
            <Button type="submit" variant="primary" isDisabled={signIn.isPending}>
              Sign in
            </Button>
          </Form>
        </div>
      </div>
    </main>
  )
}
