import { Star } from 'lucide-react'
import { motion } from 'motion/react'

import { FilmPoster } from '@/components/film/FilmPoster'

import { formatRating } from '../labels'
import type { FavoriteFilm } from '../types'

export function Favorites({ films }: { films: FavoriteFilm[] }) {
  return (
    <ul className="grid grid-cols-3 gap-4 sm:grid-cols-4 lg:grid-cols-6">
      {films.map((film, i) => (
        <motion.li
          key={film.tmdbId}
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: 0.04 * i }}
          className="space-y-2"
        >
          <FilmPoster path={film.posterPath} title={film.title} size="w342" />
          <div>
            <p className="truncate text-sm font-medium" title={film.title}>
              {film.title}
            </p>
            <p className="flex items-center gap-1 text-xs text-muted-foreground">
              {film.year ?? '—'} ·
              <Star className="size-3 fill-primary text-primary" aria-hidden />
              <span className="tabular-nums">{formatRating(film.rating)}</span>
            </p>
          </div>
        </motion.li>
      ))}
    </ul>
  )
}
