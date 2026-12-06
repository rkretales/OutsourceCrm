/**
 * A smooth path through points that never overshoots them (monotone cubic interpolation), so a smoothed line never
 * shows a peak or dip the data does not have.
 */
export function smoothPath(points: [number, number][]) {
  const n = points.length
  if (n === 0) return ''
  const [x0, y0] = points[0]!
  if (n === 1) return `M${x0},${y0}`
  const dx: number[] = []
  const slope: number[] = []
  for (let i = 0; i < n - 1; i++) {
    dx.push(points[i + 1]![0] - points[i]![0])
    slope.push((points[i + 1]![1] - points[i]![1]) / (dx[i] || 1))
  }
  const tangent: number[] = [slope[0]!]
  for (let i = 1; i < n - 1; i++) {
    const a = slope[i - 1]!
    const b = slope[i]!
    tangent.push(a * b <= 0 ? 0 : (3 * (dx[i - 1]! + dx[i]!)) / ((2 * dx[i]! + dx[i - 1]!) / a + (dx[i]! + 2 * dx[i - 1]!) / b))
  }
  tangent.push(slope[n - 2]!)

  let d = `M${x0},${y0}`
  for (let i = 0; i < n - 1; i++) {
    const [xa, ya] = points[i]!
    const [xb, yb] = points[i + 1]!
    const third = dx[i]! / 3
    d += ` C${xa + third},${ya + tangent[i]! * third} ${xb - third},${yb - tangent[i + 1]! * third} ${xb},${yb}`
  }
  return d
}

/** Round axis ticks spanning [min, max]: steps of 1, 2, 2.5 or 5 times a power of ten. */
export function niceTicks(min: number, max: number, count = 4) {
  if (max === min) max = min + 1
  const raw = (max - min) / count
  const magnitude = 10 ** Math.floor(Math.log10(raw))
  const normalised = raw / magnitude
  const step = (normalised <= 1 ? 1 : normalised <= 2 ? 2 : normalised <= 2.5 ? 2.5 : normalised <= 5 ? 5 : 10) * magnitude
  const low = Math.floor(min / step) * step
  const high = Math.ceil(max / step) * step
  const ticks: number[] = []
  for (let t = low; t <= high + step / 2; t += step) ticks.push(Math.round(t * 1e6) / 1e6)
  return ticks
}
