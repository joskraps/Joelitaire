import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

export const fieldClass = 'h-11 min-w-0 rounded-md border border-input bg-card px-3 text-sm text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:border-border disabled:text-disabled-foreground'

export function Input({ className, ...props }: ComponentProps<'input'>) {
  return <input data-slot="input" className={cn(fieldClass, 'w-full', className)} {...props} />
}
