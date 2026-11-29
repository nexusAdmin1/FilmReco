import { FilmPoster } from '@/components/film/FilmPoster'
import { useFilmSheet } from '@/components/film/useFilmSheet'
import { Skeleton } from '@/components/ui/skeleton'
import { useSimilarFilms } from '@/lib/queries/films'

/** « Plus comme celui-ci » : les recommandations TMDB du film, classées selon mon profil. */
export function SimilarFilms({ filmId }: { filmId: number }) {
  const { data, isPending, isError } = useSimilarFilms(filmId)
  const { open } = useFilmSheet()

  if (isPending) {
    return (
      <div className="grid grid-cols-3 gap-3 sm:grid-cols-4">
        {Array.from({ length: 4 }, (_, i) => (
          <Skeleton key={i} className="aspect-[2/3] rounded-md" />
        ))}
      </div>
    )
  }

  if (isError || data.length === 0) {
    return <p className="text-sm text-muted-foreground">Pas de film proche à proposer pour celui-ci.</p>
  }

  return (
    <ul className="grid grid-cols-3 gap-3 sm:grid-cols-4">
      {data.slice(0, 8).map((film) => (
        <li key={film.tmdbId}>
          <button
            type="button"
            onClick={() => open(film.tmdbId)}
            className="group w-full space-y-1.5 text-left focus-visible:outline-none"
          >
            <div className="relative transition-transform group-hover:-translate-y-0.5 group-focus-visible:ring-2 group-focus-visible:ring-ring">
              <FilmPoster path={film.posterPath} title={film.title} size="w185" />
              <span className="absolute top-1.5 right-1.5 rounded-full bg-background/85 px-1.5 py-0.5 text-xs font-semibold tabular-nums backdrop-blur">
                {Math.round(film.score)}
              </span>
            </div>
            <p className="line-clamp-2 text-xs leading-tight font-medium">{film.title}</p>
            {film.year && <p className="text-xs text-muted-foreground">{film.year}</p>}
          </button>
        </li>
      ))}
    </ul>
  )
}
