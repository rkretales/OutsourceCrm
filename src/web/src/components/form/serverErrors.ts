import type { FieldPath, FieldValues, UseFormSetError } from 'react-hook-form'
import { ApiError } from '@/api/client'

/**
 * Puts a ProblemDetails response's field errors on the matching form fields (the API's keys are
 * matched case-insensitively) and returns the message for the rest, to show above the form.
 */
export function applyServerErrors<T extends FieldValues>(
  error: unknown,
  fields: FieldPath<T>[],
  setError: UseFormSetError<T>,
): string {
  if (!(error instanceof ApiError)) return 'Something went wrong. Try again.'

  const unmatched: string[] = []
  for (const [key, messages] of Object.entries(error.problem.errors ?? {})) {
    const field = fields.find((f) => f.toLowerCase() === key.toLowerCase())
    if (field) setError(field, { message: messages.join(' ') })
    else unmatched.push(...messages)
  }

  if (unmatched.length > 0) return unmatched.join(' ')
  return error.problem.errors ? '' : error.message
}
