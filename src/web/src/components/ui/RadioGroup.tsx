import { Label, Radio, RadioGroup as AriaRadioGroup, Text, type RadioGroupProps as AriaRadioGroupProps } from 'react-aria-components'

interface RadioGroupProps extends Omit<AriaRadioGroupProps, 'children'> {
  label: string
  options: { value: string; label: string; description?: string }[]
}

export function RadioGroup({ label, options, ...props }: RadioGroupProps) {
  return (
    <AriaRadioGroup {...props} className="flex flex-col gap-1.5">
      <Label className="text-sm font-medium">{label}</Label>
      <div className="flex flex-col gap-1">
        {options.map((option) => (
          <Radio key={option.value} value={option.value} className="group flex cursor-default items-start gap-2 py-0.5 text-sm">
            <span
              aria-hidden="true"
              className="mt-0.5 flex size-4 shrink-0 items-center justify-center rounded-full border border-line-strong bg-surface group-data-[focus-visible]:outline-2 group-data-[focus-visible]:outline-offset-2 group-data-[focus-visible]:outline-focus group-data-[selected]:border-accent"
            >
              <span className="hidden size-2 rounded-full bg-accent group-data-[selected]:block" />
            </span>
            <span>
              {option.label}
              {option.description && (
                <Text slot="description" className="block text-xs text-muted">
                  {option.description}
                </Text>
              )}
            </span>
          </Radio>
        ))}
      </div>
    </AriaRadioGroup>
  )
}
