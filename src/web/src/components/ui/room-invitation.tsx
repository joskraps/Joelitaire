import { useState } from 'react'
import { Button } from './button'
import { Input } from './input'

const roomCode = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i

export function inviteCode(value: string | null) {
  return value && roomCode.test(value) ? value : ''
}

export function RoomInvitation({ mode, id }: { mode: 'coop' | 'competition' | 'race'; id: string }) {
  const [copyStatus, setCopyStatus] = useState('')
  const url = new URL(window.location.href)
  url.search = ''
  url.hash = `/${mode}?invite=${id}`

  return <div className="room-invitation">
    <label className="setup-field">Invite code <Input readOnly value={id} onFocus={event => event.currentTarget.select()} /></label>
    <Button onClick={async () => {
      try {
        await navigator.clipboard.writeText(url.href)
        setCopyStatus('Invite link copied.')
      } catch {
        setCopyStatus('Could not copy the link. Open Share manually to select it.')
      }
    }}>Copy invite link</Button>
    <p role="status" className="setup-status">{copyStatus}</p>
    <details><summary>Share manually</summary>
      <label className="setup-field">Invite link <Input readOnly value={url.href} onFocus={event => event.currentTarget.select()} /></label>
    </details>
  </div>
}
