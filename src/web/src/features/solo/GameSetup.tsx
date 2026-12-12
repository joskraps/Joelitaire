import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useState } from 'react'
import type { FormEvent } from 'react'
import type { GameOptions } from './soloApi'

export function GameSetup({ disabled, onStart }: { disabled: boolean; onStart: (options: GameOptions) => void }) {
  const [drawCount, setDrawCount] = useState<1 | 3>(1)
  const [timed, setTimed] = useState(false)
  const [minutes, setMinutes] = useState('3')

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const duration = Number(minutes)
    if (timed && (!Number.isInteger(duration) || duration < 1 || duration > 30)) return
    onStart({ drawCount, timerMinutes: timed ? duration : null })
  }

  return (
    <form className="solo-setup" onSubmit={submit}>
      <fieldset disabled={disabled}>
        <legend>Cards per draw</legend>
        <label><input type="radio" name="draw" checked={drawCount === 1} onChange={() => setDrawCount(1)} /> Draw one (Klondike)</label>
        <label><input type="radio" name="draw" checked={drawCount === 3} onChange={() => setDrawCount(3)} /> Draw three</label>
        <label><input type="checkbox" checked={timed} onChange={(event) => setTimed(event.target.checked)} /> Use a timer</label>
        {timed && <label>Minutes <Input className="w-24" type="number" min="1" max="30" step="1" required
          value={minutes} onChange={(event) => setMinutes(event.target.value)} /></label>}
      </fieldset>
      <div className="actions"><Button variant="primary" type="submit" disabled={disabled}>{disabled ? 'Dealing…' : 'Deal cards'}</Button></div>
    </form>
  )
}
