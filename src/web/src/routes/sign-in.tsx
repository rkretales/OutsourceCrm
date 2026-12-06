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
import { BrandMark, Icon, type IconName } from '@/components/ui/Icons'
import { DemoAccounts } from '@/features/auth/DemoAccounts'
import { demoUsersQuery, meQuery, providersQuery, useSignIn } from '@/features/auth/session'
import { ThemeToggle } from '@/features/shell/ThemeToggle'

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
  const { data: demoUsers = [] } = useQuery(demoUsersQuery)
  const hasDemo = demoUsers.length > 0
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
    <main className="workspace-rail flex min-h-dvh flex-col border-t-accent bg-canvas px-4 py-4 sm:px-6 sm:py-6">
      <div className={`mx-auto flex w-full justify-end ${hasDemo ? 'max-w-5xl' : 'max-w-4xl'}`}>
        <ThemeToggle />
      </div>
      <div className="flex flex-1 items-center justify-center py-4 sm:py-6">
        <div className={`grid w-full grid-cols-1 gap-5 lg:grid-cols-2 lg:items-stretch ${hasDemo ? 'max-w-5xl' : 'max-w-4xl'}`}>
          <div className={hasDemo ? 'flex flex-col gap-5' : 'contents'}>
            <section aria-label="About Outsource CRM" className="relative flex flex-col overflow-hidden rounded-lg border border-line bg-surface p-5 sm:p-6">
              <span aria-hidden="true" className="absolute inset-x-0 top-0 h-1 bg-accent" />
              <div className="flex items-center gap-3">
                <span className="inline-flex size-10 items-center justify-center rounded-md bg-accent text-accent-ink">
                  <BrandMark className="size-6" />
                </span>
                <div>
                  <p className="font-display text-lg leading-tight font-semibold tracking-tight whitespace-nowrap text-ink">Outsource CRM</p>
                  <p className="text-xs text-muted">Staff Augmentation Operations &amp; Client Portal</p>
                </div>
              </div>
              <p className="mt-4 text-sm text-ink">
                One ledger for a staff-outsourcing business: the pipeline, client contracts, placed staff, timesheets and invoices, with a
                portal for every client.
              </p>
              <ul className="mt-4 flex flex-col gap-3">
                {capabilities.map((c) => (
                  <li key={c.title} className="flex gap-3">
                    <span className="inline-flex size-8 shrink-0 items-center justify-center rounded-md bg-accent-soft text-accent">
                      <Icon name={c.icon} />
                    </span>
                    <span>
                      <span className="block text-sm font-medium text-ink">{c.title}</span>
                      <span className="block text-xs text-muted">{c.detail}</span>
                    </span>
                  </li>
                ))}
              </ul>
            </section>
            <div className="order-first flex flex-1 flex-col rounded-lg border border-line bg-surface p-5 sm:p-6 lg:order-none">
              <div className="mb-4">
                <h1 className="font-display text-xl font-semibold">Sign in</h1>
                <p className="mt-1 mb-4 text-sm text-muted">Use your work email and password.</p>
                <Form onSubmit={submit} validationBehavior="aria" className="flex flex-col gap-3.5">
                  {sso === 'failed' && (
                    <Alert>Company SSO did not sign you in. Your SSO email must be verified and match an active staff account here.</Alert>
                  )}
                  {failure && <Alert>{failure}</Alert>}
                  <FormTextField
                    control={control}
                    name="email"
                    label="Email"
                    type="email"
                    autoComplete="username"
                    placeholder="you@company.com"
                    isRequired
                  />
                  <FormTextField
                    control={control}
                    name="password"
                    label="Password"
                    type="password"
                    autoComplete="current-password"
                    placeholder="Enter your password…"
                    isRequired
                  />
                  <Button type="submit" variant="primary" isDisabled={signIn.isPending} className="mt-1 w-full">
                    Sign in
                  </Button>
                </Form>
                {providers?.authentik && (
                  <div className="mt-4 border-t border-line pt-4">
                    {/* A full page load: the browser goes to the identity provider and back. */}
                    <a
                      href="/api/auth/sso/authentik"
                      className="flex min-h-11 items-center justify-center rounded-md border border-line-strong text-sm font-medium text-ink hover:bg-subtle"
                    >
                      Sign in with company SSO
                    </a>
                  </div>
                )}
              </div>
              <p className="mt-auto border-t border-line pt-4 text-xs text-muted">
                Sessions stay scoped to your company tenant and assigned role permissions.
              </p>
            </div>
          </div>
          <DemoAccounts />
        </div>
      </div>
    </main>
  )
}

const capabilities: { title: string; detail: string; icon: IconName }[] = [
  { title: 'Multi-tenant isolation', detail: 'Every company sees only its own clients, staff and money.', icon: 'shield' },
  { title: 'Prorated seat & hourly billing', detail: 'Invoices drafted from contracts, placements and approved hours.', icon: 'receipt' },
  { title: '24/7 replayed SLA clocks', detail: 'Response and resolution targets that pause while waiting on the client.', icon: 'clock' },
]
