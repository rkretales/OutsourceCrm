import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute, redirect, useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Form } from 'react-aria-components'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { FormTextField } from '@/components/form/fields'
import { applyServerErrors } from '@/components/form/serverErrors'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { DemoAccounts } from '@/features/auth/DemoAccounts'
import { meQuery, providersQuery, useSignIn } from '@/features/auth/session'

export const Route = createFileRoute('/sign-in')({
  validateSearch: z.object({ sso: z.literal('failed').optional().catch(undefined) }),
  beforeLoad: async ({ context }) => {
    if (await context.queryClient.ensureQueryData(meQuery)) throw redirect({ to: '/' })
  },
  component: SignInPage,
})

const schema = z.object({
  email: z.email('Enter an email address.'),
  password: z.string().min(1, 'Enter your password.'),
})

function SignInPage() {
  const { sso } = Route.useSearch()
  const { data: providers } = useQuery(providersQuery)
  const navigate = useNavigate()
  const signIn = useSignIn()
  const [failure, setFailure] = useState<string | null>(null)
  const { control, handleSubmit, setError, resetField } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  })

  const submit = handleSubmit(async (credentials) => {
    setFailure(null)
    try {
      await signIn.mutateAsync(credentials)
      await navigate({ to: '/' })
    } catch (error) {
      resetField('password')
      setFailure(applyServerErrors(error, ['email', 'password'], setError) || null)
    }
  })

  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-10">
      <div className="grid w-full max-w-3xl items-start gap-6 md:grid-cols-2">
        <p className="text-sm font-semibold tracking-wide text-muted md:col-span-2">Outsource Company CRM</p>
        <div className="rounded-lg border border-line bg-surface p-6">
          <h1 className="mb-5 text-lg font-semibold">Sign in</h1>
          <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-4">
            {sso === 'failed' && (
              <Alert>Company SSO did not sign you in. Your SSO email must be verified and match an active staff account here.</Alert>
            )}
            {failure && <Alert>{failure}</Alert>}
            <FormTextField control={control} name="email" label="Email" type="email" autoComplete="username" isRequired />
            <FormTextField control={control} name="password" label="Password" type="password" autoComplete="current-password" isRequired />
            <Button type="submit" variant="primary" isDisabled={signIn.isPending}>
              Sign in
            </Button>
          </Form>
          {providers?.authentik && (
            <div className="mt-4 border-t border-line pt-4">
              {/* A full page load: the browser goes to the identity provider and back. */}
              <a
                href="/api/auth/sso/authentik"
                className="flex h-9 items-center justify-center rounded-md border border-line-strong text-sm font-medium hover:bg-subtle"
              >
                Sign in with company SSO
              </a>
            </div>
          )}
        </div>
        <DemoAccounts />
      </div>
    </main>
  )
}
