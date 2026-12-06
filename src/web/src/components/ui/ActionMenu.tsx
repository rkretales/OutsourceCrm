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
        className="inline-flex h-7 cursor-default items-center gap-1 rounded-md px-2 text-xs font-medium text-ink hover:bg-subtle focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus"
      >
        {label}
        <svg aria-hidden="true" viewBox="0 0 16 16" fill="none" className="size-3.5 shrink-0 text-muted">
          <path d="M4 6l4 4 4-4" stroke="currentColor" strokeWidth="2" vectorEffect="non-scaling-stroke" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </Button>
      <Popover className="min-w-44 overscroll-contain rounded-md border border-transparent bg-surface p-1 shadow-popover">
        <Menu
          className="focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
          onAction={(key) => onAction(String(key))}
        >
          {items.flatMap((item) => [
            ...(item.separated ? [<Separator key={`${item.id}-separator`} className="my-1 border-t border-line" />] : []),
            <MenuItem
              key={item.id}
              id={item.id}
              isDisabled={item.isDisabled}
              className="cursor-default rounded-sm px-2 py-1.5 text-sm focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus data-[disabled]:text-muted data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-focus data-[focused]:bg-subtle"
            >
              {item.label}
            </MenuItem>,
          ])}
        </Menu>
      </Popover>
    </MenuTrigger>
  )
}
