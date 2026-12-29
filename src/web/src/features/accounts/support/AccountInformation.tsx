import { useGetSupportQuery } from './supportApi'

export function AccountInformation({ privacy }: { privacy: boolean }) {
  const { data, isFetching, isError } = useGetSupportQuery()
  return (
    <main className="page-shell">
      <article className="mx-auto grid max-w-2xl gap-5 rounded-xl border border-border bg-card p-6 text-card-foreground">
        <h1 className="text-2xl font-semibold">{privacy ? 'Privacy' : 'Support'}</h1>
        {privacy ? <>
          <p>Joelitaire uses your account information to provide and protect the game service.</p>
          <section className="grid gap-2">
            <h2 className="text-lg font-semibold">Information we use</h2>
            <p>We store your username, display name, email, password hash and linked Google, Amazon or Apple account identifiers when applicable, to manage sign-in and recovery. Amazon and Apple supply account identifiers. Apple authorization is protected and retained for revocation on deletion. Your Joelitaire email is independent of linked providers and remains fixed after assignment. Session cookies keep you signed in. Game boards, results, achievements, friendships, invitations and presence provide gameplay and social features. Operational logs and metrics help diagnose and protect the service.</p>
            <p>Other players can see your public player identity and shared results. Hosting, database, email and optional Google, Amazon and Apple sign-in services process information needed to provide their respective services.</p>
          </section>
          <section className="grid gap-2">
            <h2 className="text-lg font-semibold">Keeping and deleting information</h2>
            <p>Your personal account and game records are retained while your account is active. You can permanently delete your account from Profile. Completed shared results are retained anonymously. Presence and expired invitations are cleaned up after 24 hours, with hourly cleanup.</p>
            <p>Our production retention policy targets 30 days for backups, logs and traces, 90 days for metrics, and 90 days after resolution for support correspondence. Backup recovery must preserve account deletions. Operational records needed for reliable delivery are reviewed periodically.</p>
            <p>Contact support to request access, correction or deletion of your information.</p>
            <p>Service operator: {data?.operatorName || 'Awaiting production configuration'}</p>
          </section>
        </> : <>
          <section className="grid gap-2">
            <h2 className="text-lg font-semibold">Account help</h2>
            <p>Use <a className="underline" href="#forgot-password">Forgot password</a> to recover an account with a confirmed email. For confirmation problems, sign in and use Profile to resend the confirmation. You can permanently delete your account from Profile.</p>
          </section>
          <section className="grid gap-2">
            <h2 className="text-lg font-semibold">Contact us</h2>
            <p>Describe your issue, include your username and, for game disputes, the room identifier and approximate UTC time. Never send passwords, reset links or session tokens.</p>
          </section>
        </>}
        {isFetching ? <p role="status">Loading contact information…</p> : isError ? <p role="alert">Could not load contact information.</p> : data?.email ?
          <p>Email: <a className="underline break-all" href={`mailto:${encodeURIComponent(data.email).replace(/%40(?!.*%40)/, '@')}`}>{data.email}</a></p> :
          <p>Support contact has not been configured.</p>}
        <nav aria-label="Account information" className="flex gap-4 text-sm">
          <a className="underline" href={privacy ? '#support' : '#privacy'}>{privacy ? 'Support' : 'Privacy'}</a>
          <a className="underline" href="#home">Home</a>
        </nav>
      </article>
    </main>
  )
}
