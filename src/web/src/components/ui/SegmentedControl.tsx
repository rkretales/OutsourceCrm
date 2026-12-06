import { ToggleButton, ToggleButtonGroup } from 'react-aria-components'

interface SegmentedControlProps {
  label: string
  options: { value: string; label: string }[]
  value: string
  onChange: (value: string) => void
}

/** A short row of mutually exclusive choices, such as a time window. Announced as a radio group. */
export function SegmentedControl({ label, options, value, onChange }: SegmentedControlProps) {
  return (
    <ToggleButtonGroup
      aria-label={label}
      selectionMode="single"
      disallowEmptySelection
      selectedKeys={[value]}
      onSelectionChange={(keys) => {
        const [next] = keys
        if (next !== undefined) onChange(String(next))
      }}
      className="inline-flex gap-0.5 rounded-md border border-line-strong bg-surface p-0.5"
    >
      {options.map((option) => (
        <ToggleButton
          key={option.value}
          id={option.value}
          className="segmented-item cursor-default rounded-sm px-2.5 py-1 text-xs font-medium text-muted transition-colors focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus data-[hovered]:bg-subtle data-[hovered]:text-ink data-[selected]:bg-accent data-[selected]:font-semibold data-[selected]:text-accent-ink data-[selected]:data-[hovered]:bg-accent-hover data-[selected]:data-[hovered]:text-accent-ink"
        >
          {option.label}
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  )
}
