import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useState } from 'react'
import type { FormEvent } from 'react'
import type { GameOptions } from './soloApi'

export function GameSetup({ disabled, onStart }: { disabled: boolean; onStart: (options: GameOptions) => void }) {
  const [drawCount, setDrawCount] = useState<1 | 3>(1)
  const [timed, setTimed] = useState(false)
  const [minutes, setMinutes] = useState('3')
  const duration = Number(minutes)
  const invalid = timed && (!Number.isInteger(duration) || duration < 1 || duration > 30)

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (disabled || invalid) return
    onStart({ drawCount, timerMinutes: timed ? duration : null })
  }

  return (
    <form className="setup-form" onSubmit={submit}>
      <fieldset disabled={disabled} className="setup-options">
        <legend>Cards per draw</legend>
        <label className="setup-option"><input type="radio" name="draw" checked={drawCount === 1} onChange={() => setDrawCount(1)} /> Draw one (Klondike)</label>
        <label className="setup-option"><input type="radio" name="draw" checked={drawCount === 3} onChange={() => setDrawCount(3)} /> Draw three</label>
      </fieldset>
      <fieldset disabled={disabled} className="setup-options">
        <legend>Timer</legend>
        <label className="setup-option"><input type="checkbox" checked={timed} onChange={(event) => setTimed(event.target.checked)} /> Use a timer</label>
        {timed && <div className="setup-field"><label className="setup-field">Minutes <Input type="number" min="1" max="30" step="1" required
          value={minutes} aria-invalid={invalid} aria-describedby="timer-duration-help" onChange={(event) => setMinutes(event.target.value)} /></label>
          <span id="timer-duration-help" className="text-xs text-muted-foreground" role={invalid ? 'alert' : undefined}>Use a whole number from 1 to 30.</span>
        </div>}
      </fieldset>
      <div className="setup-actions"><Button variant="primary" type="submit" disabled={disabled || invalid}>{disabled ? 'Dealing…' : 'Deal cards'}</Button></div>
    </form>
  )
}
