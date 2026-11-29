import { Globe } from 'lucide-react'
import { motion } from 'motion/react'

import { FilmPoster } from '@/components/film/FilmPoster'
import { MarkButtons } from '@/components/film/MarkButtons'
import { useFilmSheet } from '@/components/film/useFilmSheet'
import { countryName, formatRuntime } from '@/lib/labels'
import { cn } from '@/lib/utils'

import type { ReleaseFilm, ReleaseKind } from '../api'

/** Une sortie dans l'agenda : affiche, titre, affinité, pays de sortie (numérique), marques. */
export function ReleaseRow({ release, kind, index }: { release: ReleaseFilm; kind: ReleaseKind; index: number }) {
  const { open } = useFilmSheet()
  const { film } = release
  const meta = [formatRuntime(film.runtimeMinutes), film.directors[0], film.genres.slice(0, 2).join(', ')].filter(Boolean).join(' · ')
  const score = Math.round(film.score)

  return (
    <motion.li
      initial={{ opacity: 0, y: 6 }}
      animate={{ opacity: 1, y: 0, transition: { delay: Math.min(index, 8) * 0.03 } }}
      className="group relative flex items-center gap-4 rounded-xl border bg-card p-3 transition-colors hover:border-primary/40"
    >
      <button
        type="button"
        onClick={() => open(film.tmdbId)}
        className="absolute inset-0 rounded-xl focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        aria-label={`Voir la fiche de ${film.title}`}
      />
      <FilmPoster path={film.posterPath} title={film.title} size="w92" className="w-12 shrink-0" />
      <div className="min-w-0 flex-1">
        <p className="truncate font-medium">{film.title}</p>
        {film.originalTitle !== film.title && <p className="truncate text-xs text-muted-foreground italic">{film.originalTitle}</p>}
        <p className="truncate text-xs text-muted-foreground">{meta}</p>
        {kind === 'digital' && (
          <p className="mt-1 flex items-center gap-1 text-xs text-muted-foreground">
            <Globe className="size-3" aria-hidden />
            {release.country === 'FR' ? 'En France' : `D’abord ${preposition(release.country)}`}
          </p>
        )}
      </div>
      <span
        className={cn(
          'shrink-0 rounded-full px-2.5 py-1 text-sm font-semibold tabular-nums',
          score >= 70 ? 'bg-primary text-primary-foreground' : score >= 50 ? 'bg-primary/15 text-primary' : 'bg-muted text-muted-foreground',
        )}
        title={`${score} % d’affinité avec votre profil`}
      >
        {score}
      </span>
      <div className="relative z-10 hidden sm:block">
        <MarkButtons film={film} mark={film.mark} compact />
      </div>
    </motion.li>
  )
}

/** « au Canada », « aux États-Unis », « en Allemagne »… (approximation suffisante pour un libellé). */
function preposition(code: string) {
  const name = countryName(code)
  const plural: Record<string, string> = { US: 'aux', NL: 'aux', PH: 'aux', AE: 'aux' }
  const masculine = ['CA', 'JP', 'BR', 'MX', 'DK', 'PT', 'LU', 'CL', 'PE', 'MA', 'KR', 'VN', 'CN', 'NZ', 'GB']
  if (plural[code]) return `${plural[code]} ${name}`
  if (masculine.includes(code)) return `au ${name}`
  return `en ${name}`
}
