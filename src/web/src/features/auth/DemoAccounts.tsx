import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { Button } from 'react-aria-components'
import { Alert } from '@/components/ui/Alert'
import { Icon } from '@/components/ui/Icons'
import { initials } from '@/lib/initials'
import { demoUsersQuery, useDemoSignIn, type DemoUser } from './session'

/** The API names a portal account's company "<client> (client portal)"; every other account is internal staff. */
const portalSuffix = /\s*\(client portal\)\s*$/i

const isPortalCompany = (company: string) => portalSuffix.test(company)

/** One-click sign-in for the seeded demo accounts. Renders nothing when the API is not in demo mode. */
export function DemoAccounts() {
  const { data: users = [] } = useQuery(demoUsersQuery)
  const signIn = useDemoSignIn()
  const navigate = useNavigate()

  if (users.length === 0) return null

  const byCompany = [...Map.groupBy(users, (u: DemoUser) => u.company)]
  // The first internal company is the main tenant; any further one exists to show tenants cannot see each other.
  const firstInternal = byCompany.find(([company]) => !isPortalCompany(company))?.[0]

  return (
    <section aria-labelledby="demo-heading" className="flex flex-col rounded-lg border border-line bg-surface p-5 sm:p-6">
      <div className="mb-4 flex items-start justify-between gap-3">
        <div>
          <h2 id="demo-heading" className="font-display text-lg font-semibold">
            Demo accounts
          </h2>
          <p className="mt-0.5 text-sm text-muted">Sign in as any role to see what it can do. The data is fictional.</p>
        </div>
        <span className="mt-1 inline-flex shrink-0 items-center gap-1 rounded-full border border-line bg-subtle px-2 py-0.5 text-xs font-medium text-muted">
          {users.length} roles
        </span>
      </div>
      {signIn.isError && (
        <div className="mb-4">
          <Alert>That demo account could not sign in.</Alert>
        </div>
      )}
      <div className="mb-4 flex flex-col gap-5">
        {byCompany.map(([company, people]) => {
          const portal = isPortalCompany(company) || people.every((person) => /\bportal\b/i.test(person.role))
          const note = portal ? 'What the client sees' : company !== firstInternal ? 'Tenant isolation demo' : 'Internal staff'
          return (
            <div key={company} role="group" aria-label={company}>
              <div className="mb-2 flex flex-wrap items-center justify-between gap-x-3 gap-y-1">
                <div className="flex min-w-0 items-center gap-2">
                  <h3 className="min-w-0 truncate text-xs font-semibold tracking-wider text-ink uppercase">{company.replace(portalSuffix, '')}</h3>
                  <span
                    className={`inline-flex shrink-0 items-center gap-1 rounded-full border px-2 py-0.5 text-label font-medium whitespace-nowrap ${
                      portal ? 'border-info/35 bg-info-soft text-info' : 'border-accent/35 bg-accent-soft text-accent'
                    }`}
                  >
                    <Icon name={portal ? 'users' : 'briefcase'} className="size-3" />
                    {portal ? 'Client Portal' : 'Operations'}
                  </span>
                </div>
                <p className="text-xs text-muted">{note}</p>
              </div>
              <ul className="divide-y divide-line-strong overflow-hidden rounded-md border border-line-strong">
                {people.map((person) => {
                  const isPortal = portal || /\bportal\b/i.test(person.role)
                  return (
                    <li key={person.email}>
                      <Button
                        isDisabled={signIn.isPending}
                        onPress={() => signIn.mutate(person.email, { onSuccess: () => navigate({ to: '/' }) })}
                        className="group flex min-h-12 w-full cursor-default items-center gap-3 px-3 py-2 text-left text-sm transition-colors focus:outline-hidden hover:bg-subtle disabled:opacity-60 focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-focus"
                      >
                        <span
                          aria-hidden="true"
                          className={`inline-flex size-8 shrink-0 items-center justify-center rounded-full font-display text-xs font-semibold ${isPortal ? 'bg-info-soft text-info' : 'bg-accent-soft text-accent'}`}
                        >
                          {initials(person.displayName)}
                        </span>
                        <span className="flex min-w-0 flex-1 flex-col">
                          <span className="truncate font-medium text-ink">{person.displayName}</span>
                          <span className="truncate text-xs text-muted">{person.role}</span>
                        </span>
                        <Icon
                          name="arrowRight"
                          className="size-4 text-muted transition-transform group-hover:translate-x-0.5 group-hover:text-ink motion-reduce:transition-none"
                        />
                      </Button>
                    </li>
                  )
                })}
              </ul>
            </div>
          )
        })}
      </div>
      <p className="mt-auto border-t border-line pt-4 text-xs text-muted">
        Each demo account opens its own role permissions and tenant boundary. Switch workspaces any time from the top-right user menu.
      </p>
    </section>
  )
}
