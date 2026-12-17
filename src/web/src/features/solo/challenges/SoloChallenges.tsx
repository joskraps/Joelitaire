import { Button } from '@/components/ui/button'
import { Link, useNavigate, useParams } from 'react-router'
import type { ModeAvailability } from '../../home/modesApi'
import { Solo } from '../Solo'
import { useChallengeOverviewQuery, useStartChallengeMutation } from './challengeApi'

export function SoloChallenges({ accountId, mode }: { accountId: string; mode?: ModeAvailability }) {
  const { gameId } = useParams()
  if (!mode?.playable) {
    return <main className="page-shell">
      <h1>Solo Challenges</h1>
      <p role="status">{mode ? 'Solo Challenges are currently unavailable.' : 'Checking game availability…'}</p>
    </main>
  }
  return gameId ? <Solo key={gameId} accountId={accountId} challengeGameId={gameId} /> : <Today accountId={accountId} />
}

function Today({ accountId }: { accountId: string }) {
  const navigate = useNavigate()
  const { currentData: today, isError, refetch } = useChallengeOverviewQuery(accountId, {
    refetchOnMountOrArgChange: true,
    pollingInterval: 60_000,
  })
  const [start, { isLoading, isError: startError }] = useStartChallengeMutation()

  async function begin() {
    const result = await start()
    if (result.data) void navigate(`/challenges/${result.data.gameId}`)
  }

  return (
    <main className="page-shell">
      <h1>Solo Challenges</h1>
      {isError ? <div className="actions">
        <p role="alert">Could not load today’s challenge.</p>
        <Button onClick={() => void refetch()}>Retry</Button>
      </div> : !today ? <p role="status">Loading today’s challenge…</p> : (
        <section className="welcome" aria-labelledby="challenge-goal">
          <h2 id="challenge-goal">{today.name}</h2>
          <p>{today.rule}</p>
          <p className="text-sm text-muted-foreground">
            Draw {today.drawCount === 3 ? 'three' : 'one'} · Resets {new Date(today.resetsAt).toLocaleString()}
          </p>
          {today.cleared && <p>Already cleared today.</p>}
          <div className="actions">
            {today.activeGameId
              ? <Button variant="primary" asChild><Link to={`/challenges/${today.activeGameId}`}>Resume challenge</Link></Button>
              : <Button variant="primary" disabled={isLoading} onClick={() => void begin()}>
                {today.cleared ? 'Play again' : 'Start challenge'}
              </Button>}
          </div>
          {startError && <p role="alert">Could not start the challenge. Try again.</p>}
        </section>
      )}
    </main>
  )
}
