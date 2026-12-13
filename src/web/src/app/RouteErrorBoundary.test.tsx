import { render, screen } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { RouteErrorBoundary } from './RouteErrorBoundary'

function UnavailableRoute(): never {
  throw new Error('Route download failed')
}

test('shows a reload action and recovers when changing routes', () => {
  const { rerender } = render(
    <><header>Joelitaire</header><RouteErrorBoundary route="/race"><UnavailableRoute /></RouteErrorBoundary></>,
    { onCaughtError: vi.fn() },
  )
  expect(screen.getByRole('banner').textContent).toBe('Joelitaire')
  expect(screen.getByRole('alert').textContent).toMatch(/could not be loaded/)
  expect(screen.getByRole('button', { name: 'Reload page' })).toBeTruthy()

  rerender(<><header>Joelitaire</header><RouteErrorBoundary route="/home"><p>Home</p></RouteErrorBoundary></>)
  expect(screen.getByText('Home')).toBeTruthy()
})
