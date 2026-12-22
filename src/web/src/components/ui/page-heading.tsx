import type { ReactNode } from 'react'
import { Button } from './button'
import { cn } from '@/lib/cn'

export function PageHeading({ title, description, centered = false, back = true, actions }: {
  title: string
  description?: string
  centered?: boolean
  back?: boolean
  actions?: ReactNode
}) {
  return (
    <div className={cn('page-heading', centered && 'page-heading-centered')}>
      {back && <Button variant="ghost" className="page-heading-back" asChild><a href="#home">← Back to Home</a></Button>}
      <div className="page-heading-content">
        <div className="page-heading-copy">
          <h1>{title}</h1>
          {description && <p>{description}</p>}
        </div>
        {actions && <div className="page-heading-actions">{actions}</div>}
      </div>
    </div>
  )
}
