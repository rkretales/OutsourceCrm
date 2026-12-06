import {
  Checkbox as AriaCheckbox,
  CheckboxGroup as AriaCheckboxGroup,
  Label,
  Text,
  type CheckboxGroupProps as AriaCheckboxGroupProps,
} from 'react-aria-components'

interface Option {
  value: string
  label: string
  description?: string
  isDisabled?: boolean
}

interface CheckboxGroupProps extends Omit<AriaCheckboxGroupProps, 'children'> {
  label: string
  options: Option[]
}

export function CheckboxGroup({ label, options, ...props }: CheckboxGroupProps) {
  return (
    <AriaCheckboxGroup {...props} className="flex flex-col gap-1.5">
      <Label className="text-sm font-medium">{label}</Label>
      <div className="flex flex-col gap-1">
        {options.map((option) => (
          <Checkbox key={option.value} value={option.value} description={option.description} isDisabled={option.isDisabled}>
            {option.label}
          </Checkbox>
        ))}
      </div>
    </AriaCheckboxGroup>
  )
}

export function Checkbox({
  value,
  description,
  isDisabled,
  children,
}: {
  value: string
  description?: string
  isDisabled?: boolean
  children: string
}) {
  return (
    <AriaCheckbox
      value={value}
      isDisabled={isDisabled}
      className="group flex cursor-default items-start gap-2 py-0.5 text-sm data-[disabled]:opacity-60"
    >
      <span
        aria-hidden="true"
        className="mt-0.5 flex size-4 shrink-0 items-center justify-center rounded-sm border border-line-strong bg-surface group-data-[focus-visible]:outline-2 group-data-[focus-visible]:outline-offset-2 group-data-[focus-visible]:outline-focus group-data-[selected]:border-accent group-data-[selected]:bg-accent"
      >
        <svg viewBox="0 0 12 12" className="hidden size-3 fill-none stroke-accent-ink stroke-2 group-data-[selected]:block">
          <polyline points="2.5 6.5 5 9 9.5 3.5" />
        </svg>
      </span>
      <span>
        <span>{children}</span>
        {description && (
          <Text slot="description" className="block text-xs text-muted">
            {description}
          </Text>
        )}
      </span>
    </AriaCheckbox>
  )
}
