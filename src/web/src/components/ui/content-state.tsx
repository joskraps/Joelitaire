import type { ReactNode } from 'react'
import { Button } from './button'
import { Skeleton } from './skeleton'

export function LoadingState({ message }: { message: string }) {
  return <div className="content-state" role="status">
    <p>{message}</p>
    <Skeleton className="mx-auto h-4 w-2/3 max-w-64" />
    <Skeleton className="mx-auto h-4 w-1/2 max-w-48" />
  </div>
}

export function EmptyState({ children }: { children: ReactNode }) {
  return <div className="content-state content-empty">{children}</div>
}

export function RetryState({ message, action, onRetry }: {
  message: string
  action: string
  onRetry: () => void
}) {
  return <div className="content-state content-error">
    <p role="alert">{message}</p>
    <Button onClick={onRetry}>{action}</Button>
  </div>
}
