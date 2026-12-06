import { useState } from 'react'
import { Button } from 'react-aria-components'
import { Icon } from '@/components/ui/Icons'
import { applyTheme, initialTheme, type Theme } from './theme'

/** An icon button that flips the theme; its name says what pressing it will do. */
export function ThemeToggle() {
  const [theme, setTheme] = useState<Theme>(() => {
    const value = initialTheme()
    applyTheme(value)
    return value
  })
  const next: Theme = theme === 'dark' ? 'light' : 'dark'

  return (
    <Button
      aria-label={`Use ${next} theme`}
      onPress={() => {
        applyTheme(next)
        setTheme(next)
      }}
      className="inline-flex size-9 cursor-default items-center justify-center rounded-full border border-line-strong text-muted transition-colors focus:outline-hidden hover:border-ink hover:bg-subtle hover:text-ink focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus"
    >
      <Icon name={theme === 'dark' ? 'sun' : 'moon'} />
    </Button>
  )
}
