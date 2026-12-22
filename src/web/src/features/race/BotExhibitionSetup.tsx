import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { useActiveBotMatchQuery, useStartBotMatchMutation } from './botMatchApi'

const difficultyOptions = [
  { id: 'relaxed', name: 'Relaxed', seconds: 4 },
  { id: 'standard', name: 'Standard', seconds: 3 },
  { id: 'quick', name: 'Quick', seconds: 2 },
] as const

export function BotExhibitionSetup({ accountId }: { accountId: string }) {
  const navigate = useNavigate()
  const { data: active } = useActiveBotMatchQuery(accountId, { refetchOnMountOrArgChange: true })
  const [difficulty, setDifficulty] = useState<typeof difficultyOptions[number]>(difficultyOptions[1])

  const [start, { isLoading, isError }] = useStartBotMatchMutation()
  const [elapsed, setElapsed] = useState(false)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    try {
      const match = await start({
        difficulty: difficulty.id, drawCount: Number(fields.get('draw')), guaranteedSolvable: fields.has('solvable'),
        countdownMinutes: elapsed ? null : Number(fields.get('minutes')),
      }).unwrap()
      void navigate(`/race/bot/${match.id}`)
    } catch {
      // The mutation exposes the error state below.
    }
  }

  return (
    <main className="page-shell">
      <PageHeading title="Bot Exhibition" description="Race a bot on the same deal at your chosen pace." centered />
      <div className="setup-shell">
        {active?.id && <div className="setup-actions"><Button asChild><a href={`#race/bot/${active.id}`}>Resume bot race</a></Button></div>}
        <Card asChild className="setup-panel">
          <form onSubmit={(event) => void submit(event)}>
            <div className="setup-panel-heading"><h2>Race settings</h2></div>
            <fieldset className="setup-form" disabled={isLoading}>
              <div className="setup-fields">
                <label className="setup-field">Draw <NativeSelect name="draw"><option value="1">Draw One</option><option value="3">Draw Three</option></NativeSelect></label>
                <label className="setup-field">Time mode <NativeSelect value={elapsed ? 'elapsed' : 'countdown'} onChange={(event) => setElapsed(event.target.value === 'elapsed')}>
                  <option value="countdown">Countdown</option><option value="elapsed">Elapsed Time</option>
                </NativeSelect></label>
                {!elapsed && <label className="setup-field">Countdown minutes <Input name="minutes" type="number" min="1" max="30" defaultValue="10" required /></label>}
              </div>
              <label className="setup-option"><input name="solvable" type="checkbox" /> Guaranteed Solvable</label>
              <fieldset className="setup-options">
                <legend>Bot difficulty</legend>
                {difficultyOptions.map((option) => (
                  <label className="setup-option" key={option.name}>
                    <input type="radio" name="difficulty" checked={difficulty === option} onChange={() => setDifficulty(option)} />
                    <span>{option.name} · <small>{option.seconds} seconds per move</small></span>
                  </label>
                ))}
              </fieldset>
            </fieldset>
            <div className="setup-actions">
              <Button variant="primary" disabled={isLoading}>{isLoading ? 'Starting race…' : 'Start race'}</Button>
              {isError && <p role="alert">Could not start the race. Try again.</p>}
            </div>
          </form>
        </Card>
      </div>
    </main>
  )
}
