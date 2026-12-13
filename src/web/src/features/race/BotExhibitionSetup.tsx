import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Card } from '@/components/ui/card'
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
      <div className="table-header">
        <h1>Bot Exhibition</h1>
      </div>
      {active?.id && <Button asChild><a href={`#race/bot/${active.id}`}>Resume bot race</a></Button>}
      <Card asChild>
        <form onSubmit={(event) => void submit(event)}>
          <label className="flex flex-wrap items-center gap-2">Draw <NativeSelect name="draw"><option value="1">Draw One</option><option value="3">Draw Three</option></NativeSelect></label>
          <label className="flex flex-wrap items-center gap-2">Time mode <NativeSelect value={elapsed ? 'elapsed' : 'countdown'} onChange={(event) => setElapsed(event.target.value === 'elapsed')}>
            <option value="countdown">Countdown</option><option value="elapsed">Elapsed Time</option>
          </NativeSelect></label>
          {!elapsed && <label className="flex flex-wrap items-center gap-2">Countdown minutes <Input className="w-24" name="minutes" type="number" min="1" max="30" defaultValue="10" required /></label>}
          <label><input name="solvable" type="checkbox" /> Guaranteed Solvable</label>
          <fieldset>
          <legend>Bot difficulty</legend>
          {difficultyOptions.map((option) => (
            <label className="actions" key={option.name}>
              <input type="radio" name="difficulty" checked={difficulty === option} onChange={() => setDifficulty(option)} />
              {option.name} · {option.seconds} seconds per move
            </label>
          ))}
          </fieldset>
          <Button variant="primary" disabled={isLoading}>{isLoading ? 'Starting race…' : 'Start race'}</Button>
        </form>
      </Card>
      {isError && <p role="alert">Could not start the race. Try again.</p>}
    </main>
  )
}
