# Achievements and placement awards

The signed-in account menu links to **Achievements**. Each badge has distinct artwork. The left side of the bottom status bar previews the signed-in player's earned badges and leaderboard medals and links to Achievements. Server latency stays on the right. Badges and progress are private to the signed-in account. Game selection and scoring remain independent of badges.

## Single Player

| Badge | Requirement |
| --- | --- |
| First Win | Win one Single Player deal |
| Triple Draw | Win a Draw Three Single Player deal |
| Beat the Clock | Win a timed Single Player deal |
| Ten Wins | Win ten Single Player deals |
| Fifty Wins | Win fifty Single Player deals |

Count only persisted Single Player wins. Distinct qualifying games count once, including pre-release wins with enough recorded evidence. Losses, timeouts, concessions, active games, ranked Solo runs, and races do not count. Use the saved draw setting and recorded timer setting or deadline. One win may unlock multiple badges. An award records the qualifying game and its completion date where known. Treat undated historical wins as older than dated wins, order ties by game ID, and show **Earned from history** when the qualifying game has no date.

Record awards durably and idempotently after result settlement. Reconcile historical awards when the signed-in app first loads badges for the status bar or when a new win is processed. A retry, duplicate completion event, or concurrent read cannot create duplicate awards. Badge evaluation does not delay move submission.

The page shows earned badges, their rules, and progress for locked badges. Provide loading and retry states. After a newly accepted Single Player win, show one short notice listing the badges attributed to that game. Reloading the finished board does not replay the notice. Keep badges and placement awards private.

The [Achievements browser scenarios](../src/Tests/Joelitaire.E2E/features/achievements.feature) check navigation and progress for a new account and verify the mixed preview beside latency at 320 CSS pixels. Verify the first and tenth wins, a win that qualifies for multiple badges, historical wins without dates, duplicate evaluation, account isolation, and the results notice.

## Daily, Weekly, and race badges

| Badge | Requirement |
| --- | --- |
| Daily Clear | Complete a Daily Solo board |
| Weekly Clear | Complete a Weekly Solo board |
| Bot Race Win | Win a settled Bot Exhibition race |
| Bot Race Clear | Complete all four foundations in a settled Bot Exhibition race |
| Player Race Win | Win a settled Player Exhibition race |
| Player Race Clear | Complete all four foundations in a settled Player Exhibition race |
| Ranked Race Win | Win a settled Ranked Race |
| Ranked Race Clear | Complete all four foundations in a settled Ranked Race |

Use the first qualifying result per account and badge. Historical results count. Daily and Weekly clear badges use the durable Solo badge records. Race badges read from the persisted final match results. A points win can earn a win badge without earning a clear badge. A draw cannot earn a win badge. Void results never earn a badge. The status bar previews up to four icons total at every screen width. When both types are earned, show up to two badges and the two most recent medals, using spare slots for the other type. A single count shows how many earned items are hidden. The link works for players who have earned medals alone.

## Solo Challenge badges

See [Rotating Solo challenges](solo-challenges.spec.md#challenge-badges) for first clears, goal badges, and distinct challenge milestones.

## Private co-op badges

See [Private co-op](private-coop.spec.md) for cooperative wins, repeat partners, and distinct-partner milestones.

## Final leaderboard placements

Award gold for official rank 1, silver for rank 2, and bronze for rank 3 on each Daily Solo, Weekly Solo, and Ranked Race leaderboard. Use the published rank, including ties and skipped ranks. A period qualifies after its UTC reset once every run or match assigned to it has settled or been voided. An active run with no started countdown remains eligible to finish and keeps its period provisional. Exhibition races have no placement medals.

Show placement awards in a separate section near the top of Achievements, newest period first, and label dates in UTC. Derive each award from settled server standings. Each account can see at most one award per ladder and period. A provisional ranking never appears as an award. Opening Achievements refreshes the standings-based awards, and race settlement refreshes the preview. Verify historical medals, rank ties and skipped ranks, Daily time and Ranked Race win tiebreakers, a period pending settlement after reset, and account isolation.

[Account deletion](accounts.spec.md#account-deletion) removes the deleted player's private badges and leaderboard entries. Recalculate placement awards from the remaining standings. Retained anonymous shared results continue to count toward the remaining player's qualifying gameplay badges.

See [Shared-board competition](shared-board-competition.spec.md) for its four competitive badges.
Achievements uses the shared account navigation, a separate leaderboard award section and an earned-count summary for the badge collection. Use consistent centered artwork, heading and rule text, and bottom-aligned earned date or locked progress. Show both text and visual status, with visible empty, loading and retry states. Preserve the existing badge/medal definitions, result isolation, status-bar preview and order. Verify a new account and earned-progress fixtures through the [Achievements browser scenarios](../src/Tests/Joelitaire.E2E/features/achievements.feature) and browser unit tests. Follow [DESIGN.md](../DESIGN.md#account-and-results-pages).
