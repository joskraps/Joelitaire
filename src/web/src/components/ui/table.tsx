import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

export function Table({ className, ...props }: ComponentProps<'table'>) {
  return (
    <div data-slot="table-container" className="my-3 w-full overflow-x-auto">
      <table data-slot="table" className={cn('w-full border-collapse text-left [&_td]:p-2 [&_th]:p-2 [&_tr]:border-b [&_tr]:border-border', className)} {...props} />
    </div>
  )
}
