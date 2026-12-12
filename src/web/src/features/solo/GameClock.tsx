import { useEffect, useState } from 'react'

export function GameClock({ deadline, serverTime, receivedAt, onZero }: { deadline: string; serverTime: string; receivedAt: number; onZero: () => void }) {
  const duration = Date.parse(deadline) - Date.parse(serverTime)
  const [milliseconds, setMilliseconds] = useState(() => duration - Math.max(0, Date.now() - receivedAt))
  useEffect(() => {
    const started = performance.now()
    const ageAtMount = Math.max(0, Date.now() - receivedAt)
    let lastCheck = -Infinity
    function tick() {
      const now = performance.now()
      const remaining = duration - ageAtMount - (now - started)
      setMilliseconds(remaining)
      if (remaining <= 0 && now - lastCheck >= 2000) {
        lastCheck = now
        onZero()
      }
    }
    const interval = window.setInterval(tick, 250)
    tick()
    return () => window.clearInterval(interval)
  }, [duration, onZero, receivedAt])

  const seconds = Math.max(0, Math.ceil(milliseconds / 1000))
  return <span role="timer" aria-label="Time remaining">{Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}</span>
}
