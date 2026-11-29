import { AnimatePresence } from 'motion/react'
import type { ReactNode } from 'react'

import { Skeleton } from '@/components/ui/skeleton'

import { FilmCard, type RankedFilm } from './FilmCard'

interface FilmGridProps {
  films: RankedFilm[]
  extra?: (film: RankedFilm) => ReactNode
}

export function FilmGrid({ films, extra }: FilmGridProps) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <AnimatePresence mode="popLayout">
        {films.map((film, i) => (
          <FilmCard key={film.tmdbId} film={film} index={i} extra={extra?.(film)} />
        ))}
      </AnimatePresence>
    </div>
  )
}

export function FilmGridSkeleton({ count = 6 }: { count?: number }) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      {Array.from({ length: count }, (_, i) => (
        <Skeleton key={i} className="h-48 rounded-xl" />
      ))}
    </div>
  )
}
