import { Input, Label, SearchField as AriaSearchField } from 'react-aria-components'
import { Icon } from './Icons'

export function SearchField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  return (
    <AriaSearchField value={value} onChange={onChange} className="flex w-full flex-col gap-1 sm:w-80">
      <Label className="sr-only">{label}</Label>
      <div className="relative">
        <Icon name="search" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted" />
        <Input
          placeholder={label.endsWith('…') ? label : `${label}…`}
          className="h-9 w-full rounded-md border border-line-strong bg-surface pr-3 pl-9 text-sm placeholder:text-muted data-[focused]:border-accent data-[focused]:outline-2 data-[focused]:outline-accent/30 [&::-webkit-search-cancel-button]:hidden"
        />
      </div>
    </AriaSearchField>
  )
}
