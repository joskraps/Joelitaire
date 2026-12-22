import { clsx, type ClassValue } from 'clsx'
import { twMerge } from 'tailwind-merge'

export function cn(...classes: ClassValue[]): string {
  const enabledClasses = clsx(...classes)
  return twMerge(enabledClasses)
}
