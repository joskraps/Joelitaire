import { Component, type ReactNode } from 'react'
import { Button } from '@/components/ui/button'

export class RouteErrorBoundary extends Component<{ children: ReactNode; route: string }, { failed: boolean; route: string }> {
  state = { failed: false, route: this.props.route }

  static getDerivedStateFromProps({ route }: { route: string }, state: { route: string }) {
    return route === state.route ? null : { route, failed: false }
  }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  render() {
    if (this.state.failed) {
      return (
        <main className="page-shell">
          <p role="alert">This page could not be loaded.</p>
          <Button onClick={() => window.location.reload()}>Reload page</Button>
        </main>
      )
    }

    return this.props.children
  }
}
