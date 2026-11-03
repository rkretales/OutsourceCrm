import { Button as AriaButton, type ButtonProps as AriaButtonProps } from 'react-aria-components'

type Variant = 'primary' | 'secondary' | 'quiet' | 'danger'
type Size = 'md' | 'sm'

const variants: Record<Variant, string> = {
  primary: 'bg-accent text-accent-ink hover:bg-accent-hover border-transparent',
  secondary: 'bg-surface text-ink border-line-strong hover:bg-subtle',
  quiet: 'bg-transparent text-ink border-transparent hover:bg-subtle',
  danger: 'bg-danger text-white border-transparent hover:opacity-90',
}

// `sm` is for actions inside table rows, so a row with buttons is no taller than one without.
const sizes: Record<Size, string> = {
  md: 'h-9 px-3.5',
  sm: 'h-7 px-2',
}

export interface ButtonProps extends AriaButtonProps {
  variant?: Variant
  size?: Size
}

export function Button({ variant = 'secondary', size = 'md', className, ...props }: ButtonProps) {
  return (
    <AriaButton
      {...props}
      className={[
        'inline-flex items-center justify-center gap-2 rounded-md border text-sm font-medium',
        'cursor-default transition-colors disabled:cursor-not-allowed disabled:opacity-50',
        'data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-accent',
        sizes[size],
        variants[variant],
        typeof className === 'string' ? className : '',
      ].join(' ')}
    />
  )
}
