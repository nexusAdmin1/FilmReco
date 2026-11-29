import { CalendarX } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { useState } from 'react'

import { cn } from '@/lib/utils'

import type { ReleaseFilm, ReleaseKind } from '../api'
import { dayFormat, isoDate, localDate, startOfToday } from './dates'
import { ReleaseRow } from './ReleaseRow'

const weekdays = ['lun.', 'mar.', 'mer.', 'jeu.', 'ven.', 'sam.', 'dim.']

/** Lignes visibles dans une case avant « +N autres ». */
const LINES_PER_DAY = 3

interface MonthGridProps {
  year: number
  month: number
  films: ReleaseFilm[]
  kind: ReleaseKind
  /** Jour ouvert (aaaa-mm-jj), ou null pour le choix par défaut. */
  selected: string | null
  onSelect: (day: string) => void
}

/**
 * Calendrier du mois : une ligne par sortie dans chaque case, les mieux notées d'abord.
 * Un clic sur un jour affiche le détail de ses sorties à côté (en dessous sur mobile).
 */
export function MonthGrid({ year, month, films, kind, selected, onSelect }: MonthGridProps) {
  const [today] = useState(startOfToday)

  const byDay = new Map<string, ReleaseFilm[]>()
  for (const release of films) byDay.set(release.date, [...(byDay.get(release.date) ?? []), release])
  for (const list of byDay.values()) list.sort((a, b) => b.film.score - a.film.score)

  // Jour ouvert par défaut : aujourd'hui s'il a des sorties, sinon la prochaine journée chargée, sinon la première.
  const todayIso = isoDate(today)
  const days = [...byDay.keys()].sort()
  const active = selected && byDay.has(selected) ? selected : (days.find((d) => d >= todayIso) ?? days[0] ?? null)

  // Cases : du lundi de la première semaine au dimanche de la dernière.
  const first = new Date(year, month - 1, 1)
  const offset = (first.getDay() + 6) % 7
  const daysInMonth = new Date(year, month, 0).getDate()
  const cells: (Date | null)[] = [
    ...Array.from({ length: offset }, () => null),
    ...Array.from({ length: daysInMonth }, (_, i) => new Date(year, month - 1, i + 1)),
  ]
  while (cells.length % 7 !== 0) cells.push(null)

  const activeReleases = active ? (byDay.get(active) ?? []) : []

  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <div role="grid" aria-label="Calendrier des sorties" className="overflow-hidden rounded-xl border bg-border">
        <div role="row" className="grid grid-cols-7 gap-px">
          {weekdays.map((d) => (
            <div key={d} role="columnheader" className="bg-card/80 px-2 py-2 text-center text-xs tracking-wide text-muted-foreground uppercase">
              {d}
            </div>
          ))}
        </div>
        <div className="grid grid-cols-7 gap-px">
          {cells.map((date, i) => {
            if (!date) return <div key={`empty-${i}`} className="min-h-16 bg-background sm:min-h-28" aria-hidden />
            const iso = isoDate(date)
            const releases = byDay.get(iso) ?? []
            const isActive = iso === active
            const isToday = iso === todayIso
            const isPast = date < today
            return (
              <button
                key={iso}
                type="button"
                role="gridcell"
                aria-selected={isActive}
                aria-label={`${dayFormat.format(date)} : ${releases.length} sortie${releases.length > 1 ? 's' : ''}`}
                disabled={releases.length === 0}
                onClick={() => onSelect(iso)}
                className={cn(
                  'relative flex min-h-16 min-w-0 flex-col gap-1 bg-card p-1.5 text-left transition-colors sm:min-h-28 sm:p-2',
                  releases.length > 0 ? 'hover:bg-accent/60' : 'cursor-default',
                  isActive && 'bg-primary/10 ring-2 ring-primary ring-inset hover:bg-primary/15',
                  isPast && !isActive && 'opacity-60',
                )}
              >
                <span
                  className={cn(
                    'grid size-6 place-items-center rounded-full text-xs tabular-nums',
                    isToday ? 'bg-primary font-semibold text-primary-foreground' : 'text-muted-foreground',
                  )}
                >
                  {date.getDate()}
                </span>

                {/* Mobile : un point par sortie (max 4). */}
                {releases.length > 0 && (
                  <span className="flex flex-wrap gap-0.5 sm:hidden" aria-hidden>
                    {releases.slice(0, 4).map((r) => (
                      <span key={r.film.tmdbId} className={cn('size-1.5 rounded-full', scoreDot(r.film.score))} />
                    ))}
                  </span>
                )}

                {/* Desktop : une ligne par sortie. */}
                <span className="hidden min-w-0 flex-col gap-0.5 sm:flex" aria-hidden>
                  {releases.slice(0, LINES_PER_DAY).map((r) => (
                    <span key={r.film.tmdbId} className="flex min-w-0 items-center gap-1.5 text-xs leading-tight">
                      <span className={cn('size-1.5 shrink-0 rounded-full', scoreDot(r.film.score))} />
                      <span className="truncate">{r.film.title}</span>
                    </span>
                  ))}
                  {releases.length > LINES_PER_DAY && (
                    <span className="pl-3 text-[11px] text-muted-foreground">+{releases.length - LINES_PER_DAY} autres</span>
                  )}
                </span>
              </button>
            )
          })}
        </div>
      </div>

      <aside className="min-w-0 lg:sticky lg:top-24 lg:self-start" aria-live="polite">
        <AnimatePresence mode="wait">
          {active ? (
            <motion.div key={active} initial={{ opacity: 0, x: 8 }} animate={{ opacity: 1, x: 0 }} exit={{ opacity: 0 }} transition={{ duration: 0.15 }}>
              <h3 className="mb-1 font-display text-2xl first-letter:uppercase">{dayFormat.format(localDate(active))}</h3>
              <p className="mb-4 text-sm text-muted-foreground">
                {activeReleases.length} sortie{activeReleases.length > 1 ? 's' : ''}
                {kind === 'digital' ? ' en numérique' : ' au cinéma'}, les plus faites pour vous d’abord.
              </p>
              <ul className="space-y-2">
                {activeReleases.map((release, i) => (
                  <ReleaseRow key={release.film.tmdbId} release={release} kind={kind} index={i} />
                ))}
              </ul>
            </motion.div>
          ) : (
            <p className="flex items-center gap-2 text-sm text-muted-foreground">
              <CalendarX className="size-4" aria-hidden /> Aucune sortie ce mois-ci.
            </p>
          )}
        </AnimatePresence>
      </aside>
    </div>
  )
}

/** Pastille de couleur selon l'affinité (même code que le score des cartes). */
function scoreDot(score: number) {
  return score >= 70 ? 'bg-primary' : score >= 50 ? 'bg-primary/50' : 'bg-muted-foreground/40'
}
