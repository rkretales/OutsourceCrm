import {
  Button,
  FieldError,
  Label,
  ListBox,
  ListBoxItem,
  Popover,
  Select as AriaSelect,
  SelectValue,
  type Key,
} from 'react-aria-components'

interface SelectProps {
  label: string
  options: { value: string; label: string }[]
  value: string | null
  onChange: (value: string) => void
  placeholder?: string
  errorMessage?: string
  isRequired?: boolean
}

export function Select({ label, options, value, onChange, placeholder = 'Choose…', errorMessage, isRequired }: SelectProps) {
  return (
    <AriaSelect
      selectedKey={value}
      onSelectionChange={(key: Key | null) => key !== null && onChange(String(key))}
      placeholder={placeholder}
      isInvalid={Boolean(errorMessage)}
      isRequired={isRequired}
      className="flex flex-col gap-1.5"
    >
      <Label className="text-sm font-medium">{label}</Label>
      <Button className="flex h-9 cursor-default items-center justify-between gap-2 rounded-md border border-line-strong bg-surface px-3 text-left text-sm focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus">
        <SelectValue className="truncate data-[placeholder]:text-muted" />
        <svg aria-hidden="true" viewBox="0 0 16 16" fill="none" className="size-3.5 shrink-0 text-muted">
          <path d="M4 6l4 4 4-4" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </Button>
      <FieldError className="text-xs text-danger">{errorMessage}</FieldError>
      <Popover className="w-(--trigger-width) overscroll-contain rounded-md border border-transparent bg-surface p-1 shadow-popover">
        <ListBox className="max-h-64 overflow-y-auto overscroll-contain focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus">
          {options.map((option) => (
            <ListBoxItem
              key={option.value}
              id={option.value}
              className="cursor-default rounded-sm px-2 py-1.5 text-sm focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-focus data-[focused]:bg-subtle data-[selected]:font-medium"
            >
              {option.label}
            </ListBoxItem>
          ))}
        </ListBox>
      </Popover>
    </AriaSelect>
  )
}
