import { useEffect } from 'react'
import { Button } from '@/components/ui/button'
import { useGetSocialQuery, useSocialPresenceMutation } from './socialApi'

export function SocialNotifications({ accountId }: { accountId: string }) {
  const { currentData: social, refetch } = useGetSocialQuery(accountId, {
    refetchOnMountOrArgChange: true, pollingInterval: 20_000,
  })
  const [presence] = useSocialPresenceMutation()

  useEffect(() => {
    const beat = () => void presence()
    beat()
    const interval = window.setInterval(beat, 20_000)
    const events = typeof EventSource === 'undefined' ? undefined : new EventSource('/api/realtime/events')
    const refresh = () => { void refetch() }
    events?.addEventListener('connected', refresh)
    events?.addEventListener('social.changed', refresh)
    return () => { window.clearInterval(interval); events?.close() }
  }, [accountId, refetch, presence])

  const count = (social?.friends.filter(friend => friend.status === 'incoming').length ?? 0)
    + (social?.invitations.filter(invite => invite.incoming ? invite.status === 'pending' : invite.status === 'accepted' && !invite.senderSeen).length ?? 0)

  return <Button asChild variant="outline" className="relative size-9 rounded-full p-0">
    <a href="#friends" aria-label={count ? `Friends, ${count} notification${count === 1 ? '' : 's'}` : 'Friends notifications'} title="Friends and invitations">
      <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="1.7">
        <path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4" strokeLinecap="round" strokeLinejoin="round" />
      </svg>
      {count > 0 && <span className="absolute -right-1 -top-1 rounded-full bg-primary px-1 text-[10px] font-bold text-primary-foreground">{count > 99 ? '99+' : count}</span>}
    </a>
  </Button>
}
