import { Input, Label, SearchField as AriaSearchField } from 'react-aria-components'

export function SearchField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  return (
    <AriaSearchField value={value} onChange={onChange} className="flex flex-col gap-1">
      <Label className="sr-only">{label}</Label>
      <Input
        placeholder={label}
        className="h-9 w-72 rounded-md border border-line-strong bg-surface px-3 text-sm placeholder:text-muted data-[focused]:border-accent data-[focused]:outline-2 data-[focused]:outline-accent/30 [&::-webkit-search-cancel-button]:hidden"
      />
    </AriaSearchField>
  )
}
