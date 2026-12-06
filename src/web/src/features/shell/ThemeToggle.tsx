import { useState } from 'react'
import { Button } from 'react-aria-components'
import { applyTheme, initialTheme, type Theme } from './theme'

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
      className="inline-flex h-9 cursor-default items-center rounded-md px-2.5 text-sm font-medium text-muted focus:outline-hidden hover:bg-subtle hover:text-ink focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus"
    >
      {theme === 'dark' ? 'Light' : 'Dark'}
    </Button>
  )
}
