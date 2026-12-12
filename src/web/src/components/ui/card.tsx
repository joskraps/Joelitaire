import { Slot } from '@radix-ui/react-slot'
import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

export function Card({ className, asChild, ...props }: ComponentProps<'div'> & { asChild?: boolean }) {
  const Component = asChild ? Slot : 'div'
  return <Component data-slot="card" className={cn('grid content-start gap-2.5 rounded-lg border border-border bg-card p-4 text-card-foreground', className)} {...props} />
}
