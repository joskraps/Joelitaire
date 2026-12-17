import type { ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'
import { GameplayHelp } from './GameplayHelp'

export function GameplayControls({ clock, undoDisabled, concedeDisabled, onUndo, onConcede, race }: {
  clock?: ReactNode
  undoDisabled: boolean
  concedeDisabled: boolean
  onUndo: () => void
  onConcede: () => void
  race?: boolean
}) {
  return (
    <div className="actions gameplay-controls" role="group" aria-label="Game controls">
      {clock}
      <Button disabled={undoDisabled} onClick={onUndo}>Undo</Button>
      <Button className="gameplay-concede" disabled={concedeDisabled} onClick={onConcede}>Concede</Button>
      <GameplayHelp race={race} />
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button className="gameplay-more" aria-label="More actions">More</Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent side="top">
          <DropdownMenuItem disabled={concedeDisabled} onSelect={onConcede}>Concede</DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  )
}
