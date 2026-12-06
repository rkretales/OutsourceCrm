/** Initials for a person or company name: "Dana Reyes" → "DR", "Brightwater Logistics" → "BL", "Acme" → "AC". */
export function initials(name: string) {
  const words = name
    .replace(/\(.*?\)/g, '')
    .split(/[\s&-]+/)
    .filter((word) => /^[\p{L}\p{N}]/u.test(word))
  const first = words[0] ?? ''
  const letters = words.length > 1 ? first[0]! + words.at(-1)![0]! : first.slice(0, 2)
  return letters.toUpperCase()
}
