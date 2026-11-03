import { Button } from './Button'

/** Previous/next paging for a server-paged list. Renders nothing when everything fits on one page. */
export function Pagination({
  page,
  pageSize,
  total,
  onChange,
}: {
  page: number
  pageSize: number
  total: number
  onChange: (page: number) => void
}) {
  const pages = Math.max(1, Math.ceil(total / pageSize))
  if (pages === 1) return null
  const first = (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, total)

  return (
    <nav aria-label="Pages" className="mt-3 flex items-center justify-between text-sm text-muted">
      <span>
        {first}–{last} of {total}
      </span>
      <span className="flex gap-2">
        <Button size="sm" isDisabled={page <= 1} onPress={() => onChange(page - 1)}>
          Previous
        </Button>
        <Button size="sm" isDisabled={page >= pages} onPress={() => onChange(page + 1)}>
          Next
        </Button>
      </span>
    </nav>
  )
}
