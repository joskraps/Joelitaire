import { connectionQuality } from '@/lib/connectionQuality'
import { useEffect, useState } from 'react'
import { useMeasureServerLatencyMutation } from './serverStatusApi'

const probeInterval = 10_000
const dotColor = { Good: 'bg-connection-good', Fair: 'bg-ring', Slow: 'bg-destructive' }

export function ServerLatency() {
  const [measure] = useMeasureServerLatencyMutation()
  const [latency, setLatency] = useState<number | null>()

  useEffect(() => {
    let mounted = true
    let request: ReturnType<typeof measure>
    async function probe() {
      request = measure()
      try {
        const milliseconds = await request.unwrap()
        if (mounted) setLatency(milliseconds)
      } catch {
        if (mounted) setLatency(null)
      }
    }

    void probe()
    const interval = window.setInterval(() => void probe(), probeInterval)
    return () => {
      mounted = false
      window.clearInterval(interval)
      request.abort()
    }
  }, [measure])

  const quality = typeof latency === 'number' ? connectionQuality(latency) : undefined

  return (
    <span className="inline-flex items-center gap-1.5">
      {quality && (
        <span role="img" aria-label={quality + ' connection'} className={'size-2 rounded-full ' + dotColor[quality]} />
      )}
      Server latency <span className="font-medium tabular-nums text-foreground">
        {latency === undefined ? 'Measuring…' : latency === null ? 'Unavailable' : `${latency} ms`}
      </span>
    </span>
  )
}
