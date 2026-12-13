import { createRoot } from 'react-dom/client'
import { HashRouter } from 'react-router'
import { Provider } from 'react-redux'
import { createAppStore } from './app/store'
import { AccountGate } from './features/accounts/AccountGate'
import { PlayerArea } from './app/PlayerArea'
import '@fontsource-variable/geist'
import './styles.css'

createRoot(document.getElementById('root')!).render(
  <Provider store={createAppStore()}>
    <HashRouter><AccountGate>{(accountId, account) => <PlayerArea key={accountId} accountId={accountId} account={account} />}</AccountGate></HashRouter>
  </Provider>,
)
