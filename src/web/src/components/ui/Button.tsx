import { Button as AriaButton, type ButtonProps as AriaButtonProps } from 'react-aria-components'

type Variant = 'primary' | 'secondary' | 'quiet' | 'danger'

const variants: Record<Variant, string> = {
  primary: 'bg-accent text-accent-ink hover:bg-accent-hover border-transparent',
  secondary: 'bg-surface text-ink border-line-strong hover:bg-subtle',
  quiet: 'bg-transparent text-ink border-transparent hover:bg-subtle',
  danger: 'bg-danger text-white border-transparent hover:opacity-90',
}

export interface ButtonProps extends AriaButtonProps {
  variant?: Variant
}

export function Button({ variant = 'secondary', className, ...props }: ButtonProps) {
  return (
    <AriaButton
      {...props}
      className={[
        'inline-flex h-9 items-center justify-center gap-2 rounded-md border px-3.5 text-sm font-medium',
        'cursor-default transition-colors disabled:cursor-not-allowed disabled:opacity-50',
        'data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-accent',
        variants[variant],
        typeof className === 'string' ? className : '',
      ].join(' ')}
    />
  )
}
