import { Button, Menu, MenuItem, MenuTrigger, Popover, Separator } from 'react-aria-components'

export interface ActionMenuItem {
  id: string
  label: string
  isDisabled?: boolean
  /** Draws a divider above the item, to set apart actions such as rejecting. */
  separated?: boolean
}

interface ActionMenuProps {
  label: string
  /** The accessible name, when the visible label alone would be ambiguous in a list (e.g. "Move Maya Lindqvist"). */
  'aria-label'?: string
  items: ActionMenuItem[]
  onAction: (id: string) => void
}

/** A button that opens a short list of actions. Keyboard and screen-reader behaviour come from React Aria's menu. */
export function ActionMenu({ label, items, onAction, ...props }: ActionMenuProps) {
  return (
    <MenuTrigger>
      <Button
        aria-label={props['aria-label']}
        className="inline-flex h-7 cursor-default items-center gap-1 rounded-md px-2 text-xs font-medium text-ink outline-none hover:bg-subtle data-[focus-visible]:outline-2 data-[focus-visible]:outline-accent"
      >
        {label}
        <span aria-hidden className="text-muted">
          ▾
        </span>
      </Button>
      <Popover className="min-w-44 rounded-md border border-line bg-surface p-1 shadow-sm">
        <Menu className="outline-none" onAction={(key) => onAction(String(key))}>
          {items.flatMap((item) => [
            ...(item.separated ? [<Separator key={`${item.id}-separator`} className="my-1 border-t border-line" />] : []),
            <MenuItem
              key={item.id}
              id={item.id}
              isDisabled={item.isDisabled}
              className="cursor-default rounded px-2 py-1.5 text-sm outline-none data-[disabled]:text-muted data-[focused]:bg-subtle"
            >
              {item.label}
            </MenuItem>,
          ])}
        </Menu>
      </Popover>
    </MenuTrigger>
  )
}
