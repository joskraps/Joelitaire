import * as Menu from '@radix-ui/react-dropdown-menu'
import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

const dropdownItemClass = 'cursor-pointer rounded-md px-3 py-2 text-sm outline-none data-highlighted:bg-accent data-highlighted:outline-2 data-highlighted:outline-solid data-highlighted:-outline-offset-2 data-highlighted:outline-ring'

export const DropdownMenu = Menu.Root
export const DropdownMenuTrigger = Menu.Trigger
export const DropdownMenuRadioGroup = Menu.RadioGroup

export function DropdownMenuRadioItem({ className, ...props }: ComponentProps<typeof Menu.RadioItem>) {
  return <Menu.RadioItem className={cn(
    dropdownItemClass,
    className,
  )} {...props} />
}

export function DropdownMenuContent({ className, ...props }: ComponentProps<typeof Menu.Content>) {
  return (
    <Menu.Portal>
      <Menu.Content align="end" sideOffset={8}
        className={cn('min-w-52 rounded-lg border border-input bg-card p-1 text-card-foreground shadow-lg', className)}
        {...props} />
    </Menu.Portal>
  )
}

export function DropdownMenuLabel({ className, ...props }: ComponentProps<typeof Menu.Label>) {
  return <Menu.Label className={cn('max-w-64 truncate px-3 py-2 text-sm font-semibold', className)} {...props} />
}

export function DropdownMenuItem({ className, ...props }: ComponentProps<typeof Menu.Item>) {
  return <Menu.Item className={cn(
    'block data-disabled:cursor-default data-disabled:text-disabled-foreground', dropdownItemClass,
    className,
  )} {...props} />
}

export function DropdownMenuSeparator() {
  return <Menu.Separator className="my-1 border-t border-border" />
}
