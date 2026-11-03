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
      className="inline-flex h-8 cursor-default items-center rounded-md px-2 text-sm text-muted hover:bg-subtle hover:text-ink data-[focus-visible]:outline-2 data-[focus-visible]:outline-accent"
    >
      {theme === 'dark' ? 'Light' : 'Dark'}
    </Button>
  )
}
