import type { ReactNode } from 'react'
import { Table, Td, Th } from './Table'

export interface Column<T> {
  header: string
  /** Hide the header text visually but keep it for screen readers (e.g. an actions column). */
  srOnlyHeader?: boolean
  align?: 'left' | 'right'
  cell: (row: T) => ReactNode
}

interface DataTableProps<T> {
  label: string
  columns: Column<T>[]
  rows: T[] | undefined
  rowKey: (row: T) => string
  isLoading?: boolean
  empty: ReactNode
}

/** A list of records with typed columns, a loading row and an empty state. Paging and sorting happen in the API. */
export function DataTable<T>({ label, columns, rows, rowKey, isLoading, empty }: DataTableProps<T>) {
  const status = isLoading ? 'Loading…' : rows?.length === 0 ? empty : null
  return (
    <Table label={label}>
      <thead>
        <tr>
          {columns.map((column) => (
            <Th key={column.header} className={column.align === 'right' ? 'text-right' : ''}>
              {column.srOnlyHeader ? <span className="sr-only">{column.header}</span> : column.header}
            </Th>
          ))}
        </tr>
      </thead>
      <tbody>
        {status && (
          <tr>
            <Td colSpan={columns.length} className="py-8 text-center text-muted">
              {status}
            </Td>
          </tr>
        )}
        {rows?.map((row) => (
          <tr key={rowKey(row)} className="hover:bg-subtle/60">
            {columns.map((column) => (
              <Td key={column.header} className={column.align === 'right' ? 'text-right tabular-nums' : ''}>
                {column.cell(row)}
              </Td>
            ))}
          </tr>
        ))}
      </tbody>
    </Table>
  )
}
