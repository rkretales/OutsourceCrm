import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { Button } from 'react-aria-components'
import { Alert } from '@/components/ui/Alert'
import { demoUsersQuery, useDemoSignIn, type DemoUser } from './session'

/** One-click sign-in for the seeded demo accounts. Renders nothing when the API is not in demo mode. */
export function DemoAccounts() {
  const { data: users = [] } = useQuery(demoUsersQuery)
  const signIn = useDemoSignIn()
  const navigate = useNavigate()

  if (users.length === 0) return null

  const byCompany = Map.groupBy(users, (u: DemoUser) => u.company)

  return (
    <section aria-labelledby="demo-heading" className="rounded-lg border border-line bg-surface p-6">
      <h2 id="demo-heading" className="text-base font-semibold">
        Demo accounts
      </h2>
      <p className="mt-1 mb-4 text-sm text-muted">Sign in as any role to see what it can do. The data is fictional.</p>
      {signIn.isError && <Alert>That demo account could not sign in.</Alert>}
      <div className="flex flex-col gap-5">
        {[...byCompany].map(([company, people]) => (
          <div key={company} role="group" aria-label={company}>
            <h3 className="mb-2 text-xs font-semibold tracking-wide text-muted uppercase">{company}</h3>
            <ul className="divide-y divide-line rounded-md border border-line">
              {people.map((person) => (
                <li key={person.email}>
                  <Button
                    isDisabled={signIn.isPending}
                    onPress={() => signIn.mutate(person.email, { onSuccess: () => navigate({ to: '/' }) })}
                    className="flex w-full cursor-default items-center justify-between px-3 py-2 text-left text-sm hover:bg-subtle data-[focus-visible]:outline-2 data-[focus-visible]:outline-accent"
                  >
                    <span className="font-medium">{person.displayName}</span>
                    <span className="text-muted">{person.role}</span>
                  </Button>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
    </section>
  )
}
