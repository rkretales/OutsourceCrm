import { Checkbox } from 'react-aria-components'

/** A single yes/no checkbox, outside any group. */
export function CheckboxField({ label, isSelected, onChange }: { label: string; isSelected: boolean; onChange: (value: boolean) => void }) {
  return (
    <Checkbox isSelected={isSelected} onChange={onChange} className="group flex cursor-default items-center gap-2 text-sm">
      <span
        aria-hidden="true"
        className="flex size-4 shrink-0 items-center justify-center rounded-sm border border-line-strong bg-surface group-data-[focus-visible]:outline-2 group-data-[focus-visible]:outline-offset-2 group-data-[focus-visible]:outline-focus group-data-[selected]:border-accent group-data-[selected]:bg-accent"
      >
        <svg viewBox="0 0 12 12" className="hidden size-3 fill-none stroke-accent-ink stroke-2 group-data-[selected]:block">
          <polyline points="2.5 6.5 5 9 9.5 3.5" />
        </svg>
      </span>
      {label}
    </Checkbox>
  )
}
