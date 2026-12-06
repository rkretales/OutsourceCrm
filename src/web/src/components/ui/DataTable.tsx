import type { MouseEvent, ReactNode } from 'react'
import { Icon } from './Icons'
import { Table, Td, Th } from './Table'

export interface SortState {
  key: string
  direction: 'asc' | 'desc'
}

export interface Column<T> {
  header: string
  /** Hide the header text visually but keep it for screen readers (e.g. an actions column). */
  srOnlyHeader?: boolean
  align?: 'left' | 'right'
  /** Enables client-side sorting on this column when paired with `sort` and `onSortChange`. */
  sortKey?: string
  headerClassName?: string
  cellClassName?: string
  cell: (row: T) => ReactNode
}

interface DataTableProps<T> {
  label: string
  columns: Column<T>[]
  rows: T[] | undefined
  rowKey: (row: T) => string
  isLoading?: boolean
  empty: ReactNode
  /** The number of records across every page; with it the table ends in a "Showing X of Y" line. */
  total?: number
  /** What a record is called in that line, plural ("clients"). */
  noun?: string
  sort?: SortState | null
  onSortChange?: (next: SortState) => void
  /**
   * Opens a row from a click anywhere on it, for pointer users. Keyboard and screen-reader users open it from the
   * link in its first cell, which stays the real control; clicks on links and buttons inside the row are left alone.
   */
  onRowClick?: (row: T) => void
}

/** A list of records with typed columns, a loading row and an empty state. Paging happens in the API; optional headers sort the loaded page. */
export function DataTable<T>({
  label,
  columns,
  rows,
  rowKey,
  isLoading,
  empty,
  total,
  noun = 'records',
  sort,
  onSortChange,
  onRowClick,
}: DataTableProps<T>) {
  const status = isLoading ? 'Loading…' : rows?.length === 0 ? empty : null
  // Announced politely when results change (a search, a new page), since the table itself is silent.
  const announcement = isLoading ? '' : rows?.length === 0 ? 'No results.' : `${rows?.length ?? 0} shown.`
  const footer =
    total != null && rows && rows.length > 0 ? (
      <span className="tabular-nums">
        Showing {rows.length} of {total} {noun}
      </span>
    ) : undefined
  const lastColumn = columns.length - 1

  const openRow = (row: T) => (event: MouseEvent<HTMLTableRowElement>) => {
    if ((event.target as HTMLElement).closest('a, button, input, select, textarea, [role="button"]')) return
    onRowClick?.(row)
  }

  const toggleSort = (key: string) => {
    if (!onSortChange) return
    const direction = sort?.key === key && sort.direction === 'asc' ? 'desc' : 'asc'
    onSortChange({ key, direction })
  }

  return (
    <>
      <p aria-live="polite" className="sr-only">
        {announcement}
      </p>
      <Table label={label} isBusy={isLoading} footer={footer}>
        <thead>
          <tr>
            {columns.map((column) => {
              const sortable = Boolean(column.sortKey && onSortChange)
              const activeSort = sortable && sort?.key === column.sortKey ? sort?.direction ?? null : null
              return (
                <Th
                  key={column.header}
                  aria-sort={sortable ? (activeSort === 'asc' ? 'ascending' : activeSort === 'desc' ? 'descending' : 'none') : undefined}
                  className={[column.align === 'right' ? 'text-right' : '', column.headerClassName ?? ''].filter(Boolean).join(' ')}
                >
                  {column.srOnlyHeader ? (
                    <span className="sr-only">{column.header}</span>
                  ) : sortable && column.sortKey ? (
                    <button
                      type="button"
                      onClick={() => toggleSort(column.sortKey!)}
                      className={[
                        'group inline-flex cursor-pointer items-center gap-1 rounded-sm tracking-wider uppercase transition-colors hover:text-ink',
                        'focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus',
                        activeSort ? 'text-ink' : '',
                      ].join(' ')}
                    >
                      <span>{column.header}</span>
                      {activeSort && (
                        <Icon
                          name="chevronDown"
                          className={`size-3 text-ink transition-transform motion-reduce:transition-none ${
                            activeSort === 'asc' ? 'rotate-180' : ''
                          }`}
                        />
                      )}
                    </button>
                  ) : (
                    column.header
                  )}
                </Th>
              )
            })}
          </tr>
        </thead>
        <tbody>
          {status && (
            <tr>
              <Td colSpan={columns.length} className="py-10 text-center text-muted">
                {status}
              </Td>
            </tr>
          )}
          {rows?.map((row) => (
            <tr
              key={rowKey(row)}
              onClick={onRowClick ? openRow(row) : undefined}
              className={`group transition-colors hover:bg-subtle focus-within:bg-subtle/80 [&:last-child>td]:border-b-0 ${onRowClick ? 'cursor-pointer' : ''}`}
            >
              {columns.map((column, index) => (
                <Td
                  key={column.header}
                  className={[
                    column.align === 'right' ? 'text-right tabular-nums' : '',
                    column.cellClassName ?? '',
                    onRowClick && index === lastColumn ? 'relative pr-10' : '',
                  ]
                    .filter(Boolean)
                    .join(' ')}
                >
                  {column.cell(row)}
                  {onRowClick && index === lastColumn && (
                    <Icon
                      name="chevronRight"
                      className="absolute top-1/2 right-3 size-4 -translate-y-1/2 text-muted transition-[color,transform] group-hover:translate-x-0.5 group-hover:text-accent motion-reduce:transition-none"
                    />
                  )}
                </Td>
              ))}
            </tr>
          ))}
        </tbody>
      </Table>
    </>
  )
}
