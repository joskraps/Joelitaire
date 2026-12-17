# Rotating Solo challenges

The signed-in home offers **Solo Challenges** under Casual. A new challenge opens daily at midnight UTC. All players receive the same verified deal and goal for that UTC date. Each day is its own challenge. The overview shows the current goal, reset time, and whether the player has cleared it. Players may resume a saved attempt or retry the same deal without an attempt limit. An already-started attempt can finish after the reset from its saved URL.

| Challenge | Goal |
| --- | --- |
| Foundation Builder | Build the foundations to a combined 20 cards on a Draw One deal. |
| One Pass | Clear a Draw One deal with no stock recycle. The server rejects recycle and the board offers a retry after concession. |
| Draw Three Clear | Clear a verified Draw Three deal. |
| Tableau Explorer | Uncover all 21 face-down tableau cards on a Draw One deal. |
| Balanced Foundations | Build each foundation to at least rank five on a Draw One deal. |

Cycle the five goals by UTC date and vary the board from the verified pool. Persist the assigned board and goal for the day. One Pass deals keep the verified tableau and arrange stock in the order the solution uses its cards. Replay the rearranged deal to verify a clear without recycling before making it available. The server keeps the stock order and proofs private.

Show the objective and progress on the existing Solo board, including a clear message for a completed objective before a full-board win. Reuse server-validated actions, version checks, and idempotent receipts. Each account can have one active attempt per challenge date. Losses and retries never reduce badge progress. Challenge results stay separate from normal Single Player records and ranked standings.

## Challenge badges

Award First Challenge after the first distinct clear, a badge for the first clear of each goal type, Challenge Regular at 5 distinct clears, and Challenge Veteran at 20. A second clear of the same dated challenge cannot increase milestone progress. Attribute an earned badge to the qualifying attempt and show it in the private Achievements gallery and existing footer preview. Show one badge notice after accepting the action that first earns it.

Verify a shared daily assignment, board privacy, two concurrent starts, retry and resume, cross-mode rejection, goal enforcement, interrupted requests, and case where a clear earns more than one badge. Check that the home link, objective, progress, and results work on desktop and mobile.

The [Achievements and Solo Challenges browser scenarios](../src/Tests/Joelitaire.E2E/features/achievements.feature) verify entry, goal display, and resume against the live API on desktop and touch layouts.
