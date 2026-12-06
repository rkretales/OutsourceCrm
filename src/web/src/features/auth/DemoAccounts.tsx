import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { Button } from 'react-aria-components'
import { Alert } from '@/components/ui/Alert'
import { Badge, type BadgeTone } from '@/components/ui/Badge'
import { demoUsersQuery, useDemoSignIn, type DemoUser } from './session'

function groupDescriptor(company: string, people: DemoUser[], index: number): { label: string; tone: BadgeTone; note?: string } {
  const isPortal = people.some((person) => /\b(client|portal)\b/i.test(person.role)) || /portal/i.test(company)
  if (isPortal) return { label: 'Client Portal', tone: 'info' }
  const isSecondaryTenant = index > 0
  return {
    label: 'Operations',
    tone: 'accent',
    note: isSecondaryTenant ? 'Second tenant — isolation demo' : undefined,
  }
}

/** One-click sign-in for the seeded demo accounts. Renders nothing when the API is not in demo mode. */
export function DemoAccounts() {
  const { data: users = [] } = useQuery(demoUsersQuery)
  const signIn = useDemoSignIn()
  const navigate = useNavigate()

  if (users.length === 0) return null

  const byCompany = [...Map.groupBy(users, (u: DemoUser) => u.company)]

  return (
    <section aria-labelledby="demo-heading" className="rounded-lg border border-line bg-surface p-6">
      <h2 id="demo-heading" className="font-display text-base font-semibold">
        Demo accounts
      </h2>
      <p className="mt-1 mb-4 text-sm text-muted">Sign in as any role to see what it can do. The data is fictional.</p>
      {signIn.isError && <Alert>That demo account could not sign in.</Alert>}
      <div className="flex flex-col gap-5">
        {byCompany.map(([company, people], index) => {
          const descriptor = groupDescriptor(company, people, index)
          return (
            <div key={company} role="group" aria-label={company}>
              <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
                <div>
                  <h3 className="text-xs font-semibold tracking-wide text-muted uppercase">{company}</h3>
                  {descriptor.note && <p className="text-xs text-muted">{descriptor.note}</p>}
                </div>
                <Badge tone={descriptor.tone}>{descriptor.label}</Badge>
              </div>
              <ul className="divide-y divide-line overflow-hidden rounded-md border border-line">
                {people.map((person) => (
                  <li key={person.email}>
                    <Button
                      isDisabled={signIn.isPending}
                      onPress={() => signIn.mutate(person.email, { onSuccess: () => navigate({ to: '/' }) })}
                      className="flex min-h-11 w-full cursor-default items-center justify-between gap-3 px-3 py-2 text-left text-sm focus:outline-hidden hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-focus"
                    >
                      <span className="font-medium text-ink">{person.displayName}</span>
                      <span className="text-xs text-muted">{person.role}</span>
                    </Button>
                  </li>
                ))}
              </ul>
            </div>
          )
        })}
      </div>
    </section>
  )
}
