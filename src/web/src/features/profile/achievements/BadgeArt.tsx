import type { ReactNode } from 'react'

function emblem(color: string, mark: ReactNode, clear = false) {
  return <>
    <path d="M24 3 43 13v22L24 45 5 35V13Z" fill={color} stroke="#f7ede0" strokeWidth="2" />
    <g stroke="#fff8e8" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" fill="none">
      {mark}
      {clear && <path d="m17 35 4 4 9-8" />}
    </g>
  </>
}

const bot = <><rect x="14" y="13" width="20" height="16" rx="4" /><path d="M24 9v4m-5 8h1m8 0h1" /></>
const flag = <path d="M16 30V11l15 2 3 6-18-2m0-6 8 1v6m7-5v5" />
const ranked = <path d="m13 27 5-8 6 3 6-3 5 8Zm3-14 3-3m10 0 3 3" />

const designs: Record<string, ReactNode> = {
  'competition-first-win': emblem('#95482e', <path d="m12 31 10-12 8 5 7-12m-8 0h8v8" />),
  'competition-finish': emblem('#265f63', <><path d="M13 17h22v17H13Zm0-5h22M20 17v17m8-17v17" /><path d="m17 27 5 5 9-10" /></>),
  'competition-tactical': emblem('#7a5527', <path d="M12 34h24M16 30V18l8-7 8 7v12M24 18v8m-6-4h12" />),
  'competition-five-wins': emblem('#684f91', <><path d="m11 15 4 6 6-7 3 5 4-5 5 7 4-6-3 16H14Z" /><text x="24" y="30" fontSize="11" textAnchor="middle" fill="#fff8e8" stroke="none">5</text></>),
  'coop-first-win': emblem('#23645c', <><circle cx="19" cy="23" r="9" /><circle cx="29" cy="23" r="9" /></>),
  'coop-five-wins': emblem('#7c4f88', <><path d="M10 15h28M10 33h28" /><text x="24" y="30" fontSize="19" textAnchor="middle" fill="#fff8e8" stroke="none">5</text></>),
  'coop-repeat-partner': emblem('#9a512e', <path d="M12 20h24l-6-6m6 6-6 6M36 29H12l6 6m-6-6 6-6" />),
  'coop-three-partners': emblem('#315d89', <><circle cx="24" cy="14" r="4" /><circle cx="14" cy="29" r="4" /><circle cx="34" cy="29" r="4" /><path d="m22 18-6 7m10-7 6 7M18 29h12" /></>),
  'first-challenge': emblem('#3d6a53', <path d="m24 9 3 9 10 1-8 6 3 10-8-6-8 6 3-10-8-6 10-1Z" />),
  'foundation-builder': emblem('#8b4628', <><rect x="14" y="16" width="20" height="18" rx="2" /><path d="M17 12h14m-13 10h12m-12 5h12" /></>),
  'one-pass': emblem('#345990', <path d="M12 24h23m-9-9 9 9-9 9m-11-17v16" />),
  'draw-three-challenge': emblem('#785197', <path d="M13 29V13h13m-8 20V17h13m-8 20V21h13v16Z" />),
  'tableau-explorer': emblem('#227470', <><circle cx="22" cy="21" r="8" /><path d="m28 27 8 8m-14-18v8m-4-4h8" /></>),
  'balanced-foundations': emblem('#715c29', <path d="M24 11v23m-8 0h16M11 17h26l-4 10h-5l-4-10-4 10h-5Z" />),
  'challenge-regular': emblem('#6e4364', <text x="24" y="32" fontSize="24" textAnchor="middle" fill="#fff8e8" stroke="none">5</text>),
  'challenge-veteran': emblem('#874337', <text x="24" y="32" fontSize="23" textAnchor="middle" fill="#fff8e8" stroke="none">20</text>),
  'daily-clear': emblem('#8a4c13', <><circle cx="24" cy="23" r="7" /><path d="M24 11v3m0 18v3M12 23h3m18 0h3m-20-8 2 2m12 12 2 2m0-16-2 2M18 29l-2 2" /></>),
  'weekly-clear': emblem('#4c428e', <><rect x="13" y="15" width="22" height="20" rx="3" /><path d="M13 22h22m-16-10v6m10-6v6m-9 10 3 3 5-5" /></>),
  'bot-race-win': emblem('#176174', bot),
  'bot-race-clear': emblem('#254d74', bot, true),
  'player-race-win': emblem('#813e63', flag),
  'player-race-clear': emblem('#662e79', flag, true),
  'ranked-race-win': emblem('#83521b', ranked),
  'ranked-race-clear': emblem('#5b5122', ranked, true),
  'first-win': <>
    <circle cx="24" cy="24" r="22" fill="#164d3d" stroke="#87d6ae" strokeWidth="2" />
    <rect x="14" y="10" width="20" height="28" rx="4" fill="#f2f6e4" />
    <path d="M24 15c-2 4-7 6-7 10 0 3 4 4 6 1l-1 6h4l-1-6c2 3 6 2 6-1 0-4-5-6-7-10Z" fill="#164d3d" />
  </>,
  'triple-draw': <>
    <path d="m24 2 19 11v22L24 46 5 35V13Z" fill="#4e3477" stroke="#d7b6ff" strokeWidth="2" />
    <rect x="10" y="13" width="17" height="24" rx="3" fill="#ae90d5" transform="rotate(-17 18 25)" />
    <rect x="17" y="10" width="17" height="24" rx="3" fill="#cfb6ed" />
    <rect x="23" y="13" width="17" height="24" rx="3" fill="#fff5f7" transform="rotate(16 31 25)" />
    <path d="m33 19 5 7-6 4-4-6Z" fill="#a32964" />
  </>,
  'beat-the-clock': <>
    <path d="M24 2 40 8l6 16-6 16-16 6-16-6-6-16L8 8Z" fill="#21516c" stroke="#a0e6fc" strokeWidth="2" />
    <path d="M21 11h6m-3 0v4m9 2 2-2" fill="none" stroke="#e8faff" strokeWidth="3" strokeLinecap="round" />
    <circle cx="24" cy="26" r="12" fill="#143e56" stroke="#e8faff" strokeWidth="2.5" />
    <path d="M24 19v7l5 3" fill="none" stroke="#f8c96a" strokeWidth="2.5" strokeLinecap="round" />
  </>,
  'ten-wins': <>
    <path d="M5 8q19-12 38 0v17q-2 13-19 21Q7 38 5 25Z" fill="#75431d" stroke="#ffcf7d" strokeWidth="2" />
    <path d="M12 11q12-5 24 0v14q-1 8-12 15-11-7-12-15Z" fill="#9a5b29" />
    <text x="24" y="30" fill="#fff0c8" fontSize="22" fontFamily="system-ui, sans-serif" fontWeight="750" textAnchor="middle">10</text>
  </>,
  'fifty-wins': <>
    <path d="m24 2 5 4 7-1 3 6 6 3-1 7 2 6-5 5-1 7-7 1-5 5-6-2-7 1-4-6-6-3 1-7-4-6 4-5 2-7 7-1Z" fill="#8b2545" stroke="#fac5aa" strokeWidth="2" />
    <circle cx="24" cy="24" r="15" fill="#671b39" stroke="#f2bc76" strokeWidth="1.5" />
    <text x="24" y="30" fill="#ffedc4" fontSize="19" fontFamily="system-ui, sans-serif" fontWeight="750" textAnchor="middle">50</text>
  </>,
}

export function BadgeArt({ id, className }: { id: string; className?: string }) {
  return (
    <svg className={className} viewBox="0 0 48 48" aria-hidden="true" focusable="false">
      {designs[id] ?? designs['first-win']}
    </svg>
  )
}
