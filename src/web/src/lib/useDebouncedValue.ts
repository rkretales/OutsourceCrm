import { useEffect, useState } from 'react'

/** The value, once it has stopped changing for `delay` ms. Keeps typing in a search box from sending a request per key. */
export function useDebouncedValue<T>(value: T, delay = 250): T {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay)
    return () => clearTimeout(timer)
  }, [value, delay])
  return debounced
}
