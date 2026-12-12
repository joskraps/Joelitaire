import { connectionQuality } from '@/lib/connectionQuality'
import { useEffect, useState } from 'react'
import { useProbeLobbyMutation, useReportLobbyConnectionMutation } from './raceApi'
import type { LobbyConnection } from './raceApi'

export function useConnectionQuality(roomId: string | undefined, update: LobbyConnection | undefined) {
  const [lastReport, setLastReport] = useState<{ connection: LobbyConnection; receivedAt: number }>()
  const [now, setNow] = useState(Date.now)
  const [probe] = useProbeLobbyMutation()
  const [report] = useReportLobbyConnectionMutation()

  useEffect(() => {
    if (update?.id === roomId && update)
      setLastReport({ connection: update, receivedAt: Date.now() })
  }, [roomId, update])

  useEffect(() => {
    if (!roomId) return
    const id = roomId
    let closed = false
    async function measure() {
      const start = performance.now()
      try {
        await probe(id).unwrap()
        if (closed) return
        const connection = await report({ id, milliseconds: Math.round(performance.now() - start) }).unwrap()
        if (!closed) setLastReport({ connection, receivedAt: Date.now() })
      } catch {
        // The display expires a stale sample if the connection fails.
      }
    }

    void measure()
    const checks = window.setInterval(() => void measure(), 5000)
    const expiry = window.setInterval(() => setNow(Date.now()), 1000)
    return () => {
      closed = true
      window.clearInterval(checks)
      window.clearInterval(expiry)
    }
  }, [roomId, probe, report])

  return lastReport && lastReport.connection.id === roomId && now - lastReport.receivedAt < 15_000
    ? lastReport.connection : undefined
}

export function qualityLabel(milliseconds: number | null | undefined) {
  if (milliseconds == null) return 'Waiting for measurement'
  return `${connectionQuality(milliseconds)} · ${milliseconds} ms`
}
