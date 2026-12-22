import { PageHeading } from '@/components/ui/page-heading'
import { Button } from '@/components/ui/button'
import { NativeSelect } from '@/components/ui/native-select'
import { Table } from '@/components/ui/table'
import { RankedHistory } from '../../race/ranked/RankedHistory'
import { CoopHistory } from '../../coop/CoopHistory'
import { WeeklyHistory } from '../../solo/weekly/WeeklyHistory'
import { useState } from 'react'
import { useGetSoloHistoryQuery } from './soloHistoryApi'

import { ExhibitionResults } from './ExhibitionResults'
import { FastestExhibitionResults } from '../rankings/FastestExhibitionResults'
import { TopScores } from '../rankings/TopScores'

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

function SoloHistoryTable({ accountId }: { accountId: string }) {
  const [page, setPage] = useState(1)
  const { currentData: history, isError, refetch } = useGetSoloHistoryQuery(
    { accountId, page }, { refetchOnMountOrArgChange: true },
  )

  return (
    <section className="history-results" aria-label="Completed solo games">
      <h2>Single Player</h2>
      {isError ? (
        <div className="actions">
          <p role="alert">Could not load game history.</p>
          <Button onClick={() => void refetch()}>Retry history</Button>
        </div>
      ) : !history ? <p role="status">Loading game history…</p> : history.games.length === 0 ? (
        <p>You haven’t completed a solo game yet.</p>
      ) : (
        <>
          <Table>
            <thead><tr><th scope="col">Completed</th><th scope="col">Draw</th><th scope="col">Result</th><th scope="col">Score</th></tr></thead>
            <tbody>
              {history.games.map((game) => (
                <tr key={game.id}>
                  <td>{game.completedAt ? <time dateTime={game.completedAt}>
                    {dateFormat.format(new Date(game.completedAt))}
                  </time> : 'Date unavailable'}</td>
                  <td>{game.drawCount === 3 ? 'Three' : 'One'}</td>
                  <td>{game.outcome === 'won' ? 'Win' : game.timedOut ? 'Loss · time expired' : 'Loss'}</td>
                  <td>{game.score ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </Table>
          <div className="actions" aria-label="History pagination">
            <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
            <span>Page {page}</span>
            <Button disabled={!history.hasMore} onClick={() => setPage(page + 1)}>Next page</Button>
          </div>
        </>
      )}
    </section>
  )
}

export function GameHistory({ accountId }: { accountId: string }) {
  const [view, setView] = useState('solo-history')

  return (
    <main className="page-shell">
      <PageHeading title="Game history" actions={<label className="flex flex-wrap items-center gap-2">
          View
          <NativeSelect value={view} onChange={(event) => setView(event.target.value)}>
            <optgroup label="History">
              <option value="solo-history">Single Player history</option>
              <option value="daily-history">Daily Solo history</option>
              <option value="weekly-history">Weekly Solo history</option>
              <option value="bot-history">Bot Exhibition history</option>
              <option value="ranked-history">Ranked Race history</option>
              <option value="player-history">Player Exhibition history</option>
              <option value="coop-history">Private co-op history</option>
              <option value="competition-history">Shared-board competition history</option>
            </optgroup>
            <optgroup label="Rankings">
              <option value="solo-scores">Single Player top scores</option>
              <option value="bot-fastest">Bot Exhibition fastest times</option>
              <option value="player-fastest">Player Exhibition fastest times</option>
            </optgroup>
          </NativeSelect>
        </label>} />
      {view === 'ranked-history' && <RankedHistory accountId={accountId} />}
      {view === 'solo-history' && <SoloHistoryTable accountId={accountId} />}
      {view === 'daily-history' && <WeeklyHistory daily accountId={accountId} />}
      {view === 'weekly-history' && <WeeklyHistory accountId={accountId} />}
      {view === 'coop-history' && <CoopHistory accountId={accountId} />}
      {view === 'competition-history' && <CoopHistory accountId={accountId} competitive />}
      {view === 'solo-scores' && <TopScores accountId={accountId} />}
      {(view === 'bot-history' || view === 'player-history') && (
        <ExhibitionResults key={view} accountId={accountId} human={view === 'player-history'} />
      )}
      {(view === 'bot-fastest' || view === 'player-fastest') && (
        <FastestExhibitionResults key={view} accountId={accountId} human={view === 'player-fastest'} />
      )}
    </main>
  )
}
