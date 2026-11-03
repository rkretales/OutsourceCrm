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
      <Button className="flex h-9 cursor-default items-center justify-between rounded-md border border-line-strong bg-surface px-3 text-left text-sm data-[focus-visible]:outline-2 data-[focus-visible]:outline-accent">
        <SelectValue className="truncate data-[placeholder]:text-muted" />
        <span aria-hidden className="text-muted">
          ▾
        </span>
      </Button>
      <FieldError className="text-xs text-danger">{errorMessage}</FieldError>
      <Popover className="w-(--trigger-width) rounded-md border border-line bg-surface p-1 shadow-sm">
        <ListBox className="max-h-64 overflow-y-auto outline-none">
          {options.map((option) => (
            <ListBoxItem
              key={option.value}
              id={option.value}
              className="cursor-default rounded px-2 py-1.5 text-sm outline-none data-[focused]:bg-subtle data-[selected]:font-medium"
            >
              {option.label}
            </ListBoxItem>
          ))}
        </ListBox>
      </Popover>
    </AriaSelect>
  )
}
