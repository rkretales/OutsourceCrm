import { Link, type ErrorComponentProps } from '@tanstack/react-router'
import { ApiError } from '@/api/client'

/**
 * Shown in place of a page whose data failed to load. The API answers 404 both for records that do not
 * exist and for records outside the user's data scope, so the message does not say which.
 */
export function RouteError({ error }: ErrorComponentProps) {
  const notFound = error instanceof ApiError && error.status === 404
  return (
    <div role="alert" className="rounded-lg border border-line bg-surface p-6">
      <h1 className="text-lg font-semibold">{notFound ? 'Not found' : 'Something went wrong'}</h1>
      <p className="mt-2 text-sm text-muted">
        {notFound
          ? 'This record could not be found. It may have been removed, or it is not shared with you.'
          : error instanceof Error
            ? error.message
            : 'Try again in a moment.'}
      </p>
      <Link to="/" className="mt-4 inline-block text-sm text-accent underline">
        Go to home
      </Link>
    </div>
  )
}
