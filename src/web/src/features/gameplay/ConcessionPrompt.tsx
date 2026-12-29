import { Button } from '@/components/ui/button'

export function ConcessionPrompt({ message, disabled = false, onConfirm, onCancel }: {
  message: string
  disabled?: boolean
  onConfirm: () => void
  onCancel: () => void
}) {
  return <section className="notice concession-notice" aria-label="Confirm concession"
    onKeyDown={event => { if (event.key === 'Escape' && !disabled) onCancel() }}>
    <p>{message}</p>
    <div className="actions">
      <Button variant="destructive" disabled={disabled} onClick={onConfirm}>Confirm concession</Button>
      <Button autoFocus disabled={disabled} onClick={onCancel}>Keep playing</Button>
    </div>
  </section>
}
