import { Bookmark, Sparkles } from 'lucide-react'
import { motion } from 'motion/react'
import type { ReactNode } from 'react'

import { Badge } from '@/components/ui/badge'
import type { RankedFilm } from '@/lib/api/films'
import { formatRuntime, reasonLabel } from '@/lib/labels'
import { cn } from '@/lib/utils'

import { FilmPoster } from './FilmPoster'
import { MarkButtons } from './MarkButtons'
import { useFilmSheet } from './useFilmSheet'

export type { RankedFilm }

interface FilmCardProps {
  film: RankedFilm
  index?: number
  /** Ligne supplémentaire sous le titre (ex. les scores des deux amis). */
  extra?: ReactNode
}

/** Carte d'un film classé par affinité : affiche, score, raisons, synopsis. Un clic ouvre la fiche. */
export function FilmCard({ film, index = 0, extra }: FilmCardProps) {
  const { open } = useFilmSheet()
  const meta = [film.year, formatRuntime(film.runtimeMinutes), film.directors[0]].filter(Boolean).join(' · ')

  return (
    <motion.article
      layout
      initial={{ opacity: 0, y: 16 }}
      animate={{ opacity: 1, y: 0, transition: { delay: Math.min(index, 12) * 0.04, duration: 0.35, ease: 'easeOut' } }}
      exit={{ opacity: 0, scale: 0.96, transition: { duration: 0.2 } }}
      className="group relative flex gap-4 rounded-xl border bg-card p-4 transition-colors hover:border-primary/40"
    >
      {/* Toute la carte est cliquable ; les boutons d'action passent au-dessus. */}
      <button
        type="button"
        onClick={() => open(film.tmdbId)}
        className="absolute inset-0 z-0 cursor-pointer rounded-xl focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        aria-label={`Voir la fiche de ${film.title}`}
      />
      <div className="relative w-24 shrink-0 sm:w-28">
        <FilmPoster path={film.posterPath} title={film.title} size="w185" />
        {film.inWatchlist && (
          <span
            className="absolute top-1.5 left-1.5 rounded-full bg-background/80 p-1 text-primary backdrop-blur"
            title="Dans votre watchlist"
          >
            <Bookmark className="size-3.5 fill-current" aria-label="Dans votre watchlist" />
          </span>
        )}
      </div>

      <div className="flex min-w-0 flex-1 flex-col gap-2">
        <div className="flex items-start gap-3">
          <div className="min-w-0 flex-1">
            <h3 className="font-display text-2xl leading-tight">{film.title}</h3>
            {film.originalTitle !== film.title && (
              <p className="truncate text-xs text-muted-foreground italic">{film.originalTitle}</p>
            )}
            <p className="mt-1 text-sm text-muted-foreground">{meta}</p>
            {extra}
          </div>
          <ScoreRing score={film.score} />
        </div>

        {film.overview && <p className="line-clamp-3 text-sm text-muted-foreground">{film.overview}</p>}

        <div className="mt-auto flex flex-wrap items-center gap-1.5 pt-1">
          {film.reasons.map((r) => (
            <Badge key={`${r.dimension}-${r.key}`} variant="secondary">
              {reasonLabel(r.dimension, r.key)}
            </Badge>
          ))}
          {film.similarTo.length > 0 && (
            <span className="flex items-center gap-1 text-xs text-muted-foreground">
              <Sparkles className="size-3 text-primary" aria-hidden />
              Comme {film.similarTo.join(', ')}
            </span>
          )}
          <div className="relative z-10 ml-auto">
            <MarkButtons film={film} mark={film.mark} compact />
          </div>
        </div>
      </div>
    </motion.article>
  )
}

/** Score d'affinité en anneau (0-100). */
function ScoreRing({ score }: { score: number }) {
  const radius = 18
  const circumference = 2 * Math.PI * radius
  const value = Math.round(score)

  return (
    <div className="relative size-12 shrink-0" title={`${value} % d'affinité avec votre profil`}>
      <svg viewBox="0 0 44 44" className="size-full -rotate-90" aria-hidden>
        <circle cx="22" cy="22" r={radius} fill="none" strokeWidth="3" className="stroke-border" />
        <motion.circle
          cx="22"
          cy="22"
          r={radius}
          fill="none"
          strokeWidth="3"
          strokeLinecap="round"
          className={cn(value >= 70 ? 'stroke-primary' : value >= 50 ? 'stroke-primary/60' : 'stroke-muted-foreground')}
          strokeDasharray={circumference}
          initial={{ strokeDashoffset: circumference }}
          animate={{ strokeDashoffset: circumference * (1 - value / 100) }}
          transition={{ duration: 0.8, ease: 'easeOut' }}
        />
      </svg>
      <span className="absolute inset-0 flex items-center justify-center text-sm font-semibold tabular-nums">
        {value}
        <span className="sr-only"> % d'affinité</span>
      </span>
    </div>
  )
}
