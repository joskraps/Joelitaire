import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'
import { fieldClass } from './input'

export function NativeSelect({ className, ...props }: ComponentProps<'select'>) {
  return <select data-slot="native-select" className={cn(fieldClass, className)} {...props} />
}
