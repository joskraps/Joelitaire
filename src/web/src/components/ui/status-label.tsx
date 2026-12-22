import type { ReactNode } from 'react'

export function StatusLabel({ children, tone = 'neutral' }: {
  children: ReactNode
  tone?: 'positive' | 'neutral' | 'warning' | 'destructive'
}) {
  return <span className="status-label" data-tone={tone}>{children}</span>
}
