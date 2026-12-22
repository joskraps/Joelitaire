import { Slot } from '@radix-ui/react-slot'
import { cva } from 'class-variance-authority'
import type { VariantProps } from 'class-variance-authority'
import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

export const buttonVariants = cva(
  'inline-flex min-h-11 min-w-11 w-fit items-center justify-center rounded-md border px-3.5 py-2 text-sm font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-default disabled:border-border disabled:bg-card disabled:hover:bg-card disabled:active:bg-card disabled:text-disabled-foreground',
  {
    variants: {
      variant: {
        primary: 'border-input bg-primary text-primary-foreground hover:bg-primary-hover active:bg-primary-pressed',
        outline: 'border-input bg-transparent text-foreground hover:bg-accent active:bg-accent-pressed',
        ghost: 'border-transparent hover:bg-accent active:bg-accent-pressed',
        destructive: 'border-destructive bg-destructive text-background hover:brightness-95 active:brightness-90',
      },
    },
    defaultVariants: { variant: 'outline' },
  },
)

type ButtonProps = ComponentProps<'button'> & VariantProps<typeof buttonVariants> & { asChild?: boolean }

export function Button({ className, variant, asChild, ...props }: ButtonProps) {
  const Component = asChild ? Slot : 'button'
  return <Component data-slot="button" className={cn(buttonVariants({ variant }), className)} {...props} />
}
