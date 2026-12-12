export function connectionQuality(milliseconds: number) {
  if (milliseconds <= 150) return 'Good'
  if (milliseconds <= 300) return 'Fair'
  return 'Slow'
}
