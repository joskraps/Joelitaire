const medalColors = { 1: '#e9bd66', 2: '#afc7d7', 3: '#dc9b79' }

export const medalNames = { 1: 'Gold', 2: 'Silver', 3: 'Bronze' }

export function MedalArt({ rank, className }: { rank: keyof typeof medalNames; className: string }) {
  return (
    <svg aria-hidden="true" focusable="false" viewBox="0 0 32 32" className={className}>
      <path d="M8 2h16l-5 13h-6Z" fill="#456d7e" />
      <circle cx="16" cy="21" r="9" fill={medalColors[rank]} />
      <text x="16" y="25" textAnchor="middle" fontSize="11" fontWeight="700" fill="#242017">{rank}</text>
    </svg>
  )
}
