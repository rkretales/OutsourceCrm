export type Theme = 'light' | 'dark'

const storageKey = 'outsourcecrm.theme'

function stored(): Theme | null {
  try {
    const value = localStorage.getItem(storageKey)
    return value === 'light' || value === 'dark' ? value : null
  } catch {
    return null
  }
}

/** The saved choice, else the operating system's preference. */
export function initialTheme(): Theme {
  return stored() ?? (window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light')
}

export function applyTheme(theme: Theme) {
  document.documentElement.dataset.theme = theme
  document.documentElement.style.colorScheme = theme
  const meta = document.querySelector<HTMLMetaElement>('meta[name="theme-color"]')
  if (meta) {
    const color = theme === 'dark' ? meta.dataset.darkColor : meta.dataset.lightColor
    if (color) meta.setAttribute('content', color)
  }
  try {
    localStorage.setItem(storageKey, theme)
  } catch {
    // Storage can be unavailable (private windows); the theme still applies for this visit.
  }
}
