import { useId, useRef } from 'react'
import { Button } from '@/components/ui/button'

export function GameplayHelp({ race = false, challenge, coop = false, competitive = false }: {
  race?: boolean; challenge?: { rule: string; allowRecycle: boolean } | null; coop?: boolean; competitive?: boolean
}) {
  const trigger = useRef<HTMLButtonElement>(null)
  const dialog = useRef<HTMLDialogElement>(null)
  const title = useId()

  return (
    <>
      <Button ref={trigger} type="button" aria-haspopup="dialog" onClick={() => dialog.current?.showModal()}>Help</Button>
      <dialog ref={dialog} className="gameplay-help" aria-labelledby={title} onClose={() => trigger.current?.focus()}>
        <div className="flex items-center justify-between gap-3">
          <h2 id={title}>How to play</h2>
          <form method="dialog">
            <Button type="submit">Close</Button>
          </form>
        </div>
        <div className="gameplay-help-body">
          <section className="grid gap-2">
            <h3 className="font-semibold">Controls</h3>
            <ul className="grid list-disc gap-1 ps-5">
              <li>Tap or click a card or stack, then choose its destination. You can also drag cards.</li>
              <li>Use Tab to reach a card or pile and Enter or Space to select it.</li>
              <li>Double-click an eligible card to send it to its foundation.</li>
              <li>Draw from stock to reveal cards. {challenge?.allowRecycle === false
                ? 'You get one pass through the stock.' : 'When the stock is empty, use it to recycle the waste.'}</li>
            </ul>
          </section>
          <section className="grid gap-2">
            <h3 className="font-semibold">Klondike rules</h3>
            <ul className="grid list-disc gap-1 ps-5">
              <li>Build tableau columns in descending rank and alternate red and black. Only a king or a stack led by a king can fill an empty column.</li>
              <li>Build each foundation from ace to king in the same suit. Only the top waste card can be played.</li>
              <li>{competitive ? 'Alternate moves, draws, flips, recycles or passes. The higher score wins when the board is completed or play stalls.' :
                coop ? 'Take turns on one board. Move, draw, recycle, flip an exposed face-down card, or pass. Complete all four foundations together.' :
                challenge?.rule ?? (race ? 'The first player to complete the foundations wins. If neither completes, final scores decide.' : 'Complete all four foundations to win.')}</li>
              {!challenge && !coop && <li>{race ? 'The first legal card move or stock action starts the shared clock.' : 'If you enabled a timer, the first legal card move or stock action starts it.'} The clock keeps running while Help is open.</li>}
              {competitive && <li>First foundation placement +10, reveal +5, first waste-to-tableau placement +5. Foundation retreat −10 and recycle −20. Two consecutive passes or two recycles without scoring end the game.</li>}
            </ul>
          </section>
        </div>
      </dialog>
    </>
  )
}
