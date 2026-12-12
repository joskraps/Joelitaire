import { useEffect } from 'react'
import type { LobbyConnection, RaceRoom } from './raceApi'

export function useLobbyUpdates(roomId: string | undefined, receive: (room: RaceRoom) => void, refresh: () => void, onConnection: (connection: LobbyConnection) => void) {
  useEffect(() => {
    if (!roomId) return
    const events = new EventSource('/api/realtime/events')
    events.addEventListener('connected', refresh)
    events.addEventListener('race.lobby', (event: MessageEvent<string>) => {
      const message = JSON.parse(event.data) as { data: RaceRoom }
      if (message.data.id === roomId) receive(message.data)
    })
    events.addEventListener('race.connection', (event: MessageEvent<string>) => {
      const message = JSON.parse(event.data) as { data: LobbyConnection }
      if (message.data.id === roomId) onConnection(message.data)
    })
    return () => events.close()
  }, [roomId, receive, refresh, onConnection])
}
