import { AccountPage } from '@/app/AccountPage'
import { Card } from '@/components/ui/card'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { StatusLabel } from '@/components/ui/status-label'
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
      {isError ? <RetryState message="Could not load game history." action="Retry history" onRetry={() => void refetch()} />
        : !history ? <LoadingState message="Loading game history…" /> : <>
          {history.games.length === 0 ? <EmptyState>{page > 1 ? 'No results on this page.' : "You haven’t completed a solo game yet."}</EmptyState> : <Table aria-label="Completed solo games">
            <thead><tr><th scope="col">Completed</th><th scope="col">Draw</th><th scope="col">Result</th><th scope="col" className="history-number">Score</th></tr></thead>
            <tbody>
              {history.games.map((game) => (
                <tr key={game.id}>
                  <td>{game.completedAt ? <time dateTime={game.completedAt}>
                    {dateFormat.format(new Date(game.completedAt))}
                  </time> : 'Date unavailable'}</td>
                  <td>{game.drawCount === 3 ? 'Three' : 'One'}</td>
                  <td><StatusLabel tone={game.outcome === 'won' ? 'positive' : 'destructive'}>{game.outcome === 'won' ? 'Win' : game.timedOut ? 'Loss · time expired' : 'Loss'}</StatusLabel></td>
                  <td className="history-number">{game.score ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </Table>}
          {(history.games.length > 0 || page > 1 || history.hasMore) && <HistoryPagination page={page} hasNext={history.hasMore} onChange={setPage} />}
        </>}
    </section>
  )
}

export function GameHistory({ accountId }: { accountId: string }) {
  const [view, setView] = useState('solo-history')

  return (
    <AccountPage title="Game history" description="Review completed games and personal rankings.">
      <Card className="account-card"><label className="history-selector">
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
        </label></Card>
      <Card className="account-card history-panel">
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
    </Card>
    </AccountPage>
  )
}
