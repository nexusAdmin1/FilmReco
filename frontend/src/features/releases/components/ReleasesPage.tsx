import { ChevronLeft, ChevronRight, Clapperboard, MonitorPlay, RefreshCw } from 'lucide-react'
import { motion } from 'motion/react'
import { useState } from 'react'
import { useSearchParams } from 'react-router'

import { FilmGrid } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'
import { cn } from '@/lib/utils'

import { useReleases, type ReleaseFilm, type ReleaseKind } from '../api'
import { ReleaseRow } from './ReleaseRow'

const kinds = [
  { id: 'cinema', param: 'cinema', label: 'Au cinéma', icon: Clapperboard },
  { id: 'digital', param: 'numerique', label: 'En numérique', icon: MonitorPlay },
] as const

/** Au moins ce score pour figurer dans « Pour vous ce mois-ci ». */
const HIGHLIGHT_SCORE = 65

const monthFormat = new Intl.DateTimeFormat('fr-FR', { month: 'long', year: 'numeric' })
const dayFormat = new Intl.DateTimeFormat('fr-FR', { weekday: 'long', day: 'numeric', month: 'long' })

function parseMonth(raw: string | null): { year: number; month: number } {
  const now = new Date()
  const match = raw?.match(/^(\d{4})-(\d{2})$/)
  if (match) {
    const year = Number(match[1])
    const month = Number(match[2])
    if (month >= 1 && month <= 12) return { year, month }
  }
  return { year: now.getFullYear(), month: now.getMonth() + 1 }
}

const monthParam = (year: number, month: number) => `${year}-${String(month).padStart(2, '0')}`

/** Une date « 2026-12-05 » lue comme une date locale (pas UTC, sinon le jour peut glisser). */
const localDate = (iso: string) => {
  const [y = 1970, m = 1, d = 1] = iso.split('-').map(Number)
  return new Date(y, m - 1, d)
}

function startOfToday() {
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  return today
}

export function ReleasesPage() {
  const [params, setParams] = useSearchParams()
  const { year, month } = parseMonth(params.get('mois'))
  const kind: ReleaseKind = params.get('type') === 'numerique' ? 'digital' : 'cinema'
  const { data, isPending, isError, error, refetch, isFetching, isPlaceholderData } = useReleases(year, month, kind)

  function update(changes: Record<string, string | null>) {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        for (const [key, value] of Object.entries(changes)) {
          if (value === null) next.delete(key)
          else next.set(key, value)
        }
        return next
      },
      { preventScrollReset: true },
    )
  }

  function shiftMonth(delta: number) {
    const d = new Date(year, month - 1 + delta, 1)
    const now = new Date()
    const isCurrent = d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth()
    update({ mois: isCurrent ? null : monthParam(d.getFullYear(), d.getMonth() + 1) })
  }

  const title = monthFormat.format(new Date(year, month - 1, 1))

  return (
    <>
      <PageHeader
        eyebrow="Sorties"
        title="Le calendrier des sorties."
        description={
          kind === 'cinema'
            ? 'Les films qui sortent en salles en France, avec votre affinité pour chacun.'
            : 'La première sortie numérique (achat, location ou streaming), où qu’elle ait lieu dans le monde : un film sorti en VOD au Canada est déjà visible en VO.'
        }
      />

      <div className="mb-8 flex flex-wrap items-center justify-between gap-4">
        <div role="tablist" aria-label="Type de sortie" className="inline-flex rounded-lg border bg-card/60 p-1">
          {kinds.map((k) => {
            const active = k.id === kind
            return (
              <button
                key={k.id}
                type="button"
                role="tab"
                aria-selected={active}
                onClick={() => update({ type: k.id === 'cinema' ? null : k.param })}
                className={cn(
                  'relative flex items-center gap-2 rounded-md px-4 py-1.5 text-sm transition-colors',
                  active ? 'text-primary-foreground' : 'text-muted-foreground hover:text-foreground',
                )}
              >
                {active && (
                  <motion.span layoutId="releases-tab" className="absolute inset-0 rounded-md bg-primary" transition={{ type: 'spring', stiffness: 500, damping: 40 }} />
                )}
                <k.icon className="relative size-4" aria-hidden />
                <span className="relative">{k.label}</span>
              </button>
            )
          })}
        </div>

        <div className="flex items-center gap-1">
          <Button variant="ghost" size="icon" onClick={() => shiftMonth(-1)} aria-label="Mois précédent">
            <ChevronLeft aria-hidden />
          </Button>
          <h2 className="w-44 text-center font-display text-2xl first-letter:uppercase" aria-live="polite">
            {title}
          </h2>
          <Button variant="ghost" size="icon" onClick={() => shiftMonth(1)} aria-label="Mois suivant">
            <ChevronRight aria-hidden />
          </Button>
        </div>
      </div>

      {isPending ? (
        <div className="space-y-3">
          <p className="text-sm text-muted-foreground">Recherche des sorties du mois…</p>
          {Array.from({ length: 5 }, (_, i) => (
            <Skeleton key={i} className="h-24 rounded-xl" />
          ))}
        </div>
      ) : isError ? (
        <div className="space-y-4">
          <p className="text-destructive">{errorMessage(error)}</p>
          <Button variant="outline" onClick={() => refetch()}>
            <RefreshCw aria-hidden /> Réessayer
          </Button>
        </div>
      ) : (
        <div className={cn('transition-opacity', isPlaceholderData && 'opacity-50')}>
          <Toolbar kind={kind} count={data.films.length} isFetching={isFetching} onRefresh={() => refetch()} />
          {data.films.length === 0 ? (
            <p className="text-muted-foreground">Aucune sortie trouvée pour ce mois-ci.</p>
          ) : (
            <Calendar films={data.films} kind={kind} showHighlights={!data.profileIsEmpty} />
          )}
        </div>
      )}
    </>
  )
}

function Toolbar({ kind, count, isFetching, onRefresh }: { kind: ReleaseKind; count: number; isFetching: boolean; onRefresh: () => void }) {
  return (
    <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
      <p className="text-sm text-muted-foreground">
        {count} films · déjà vus et écartés exclus · le chiffre est votre affinité (sur 100).
      </p>
      <div className="flex items-center gap-2">
        {kind === 'digital' && <PlatformsToggle />}
        <Button variant="ghost" size="sm" onClick={onRefresh} disabled={isFetching}>
          <RefreshCw className={isFetching ? 'animate-spin' : undefined} aria-hidden /> Actualiser
        </Button>
      </div>
    </div>
  )
}

function Calendar({ films, kind, showHighlights }: { films: ReleaseFilm[]; kind: ReleaseKind; showHighlights: boolean }) {
  const highlights = showHighlights
    ? [...films].sort((a, b) => b.film.score - a.film.score).filter((f) => f.film.score >= HIGHLIGHT_SCORE).slice(0, 4)
    : []

  const days = new Map<string, ReleaseFilm[]>()
  for (const release of films) days.set(release.date, [...(days.get(release.date) ?? []), release])

  const [today] = useState(startOfToday)

  return (
    <div className="space-y-12">
      {highlights.length > 0 && (
        <section className="space-y-4">
          <h2 className="font-display text-3xl">Pour vous ce mois-ci</h2>
          <FilmGrid films={highlights.map((h) => h.film)} />
        </section>
      )}

      <section className="space-y-8" aria-label="Jour par jour">
        {[...days.entries()].map(([date, releases]) => {
          const day = localDate(date)
          const isToday = day.getTime() === today.getTime()
          const isPast = day < today
          return (
            <div key={date} className="grid grid-cols-1 gap-3 md:grid-cols-[11rem_minmax(0,1fr)]">
              <h3 className={cn('pt-2 text-sm md:sticky md:top-24 md:self-start', isPast && 'text-muted-foreground')}>
                <span className="font-medium first-letter:uppercase">{dayFormat.format(day)}</span>
                {isToday && <span className="ml-2 rounded-full bg-primary px-2 py-0.5 text-xs text-primary-foreground">Aujourd’hui</span>}
              </h3>
              <ul className="min-w-0 space-y-2">
                {releases.map((release, i) => (
                  <ReleaseRow key={release.film.tmdbId} release={release} kind={kind} index={i} />
                ))}
              </ul>
            </div>
          )
        })}
      </section>
    </div>
  )
}
