import { LoaderCircle, Search } from 'lucide-react'
import { useDeferredValue, useState } from 'react'

import { FilmPoster } from '@/components/film/FilmPoster'
import { Input } from '@/components/ui/input'
import { errorMessage } from '@/lib/api/client'

import { useFilmSearch } from '../hooks/queries'
import type { FilmSearchResult } from '../types'

interface CandidateSearchProps {
  initialQuery: string
  initialYear: number | null
  disabled: boolean
  onPick: (film: FilmSearchResult) => void
}

/** Recherche TMDB pour choisir le bon film à la main. */
export function CandidateSearch({ initialQuery, initialYear, disabled, onPick }: CandidateSearchProps) {
  const [query, setQuery] = useState(initialQuery)
  const [year, setYear] = useState(initialYear?.toString() ?? '')
  const deferredQuery = useDeferredValue(query)
  const parsedYear = /^\d{4}$/.test(year) ? Number(year) : undefined
  const search = useFilmSearch(deferredQuery, parsedYear)

  return (
    <div className="space-y-4">
      <div className="flex gap-2">
        <div className="relative flex-1">
          <Search className="absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Titre du film"
            aria-label="Titre du film"
            className="pl-9"
            maxLength={200}
          />
        </div>
        <Input
          value={year}
          onChange={(e) => setYear(e.target.value.replace(/\D/g, '').slice(0, 4))}
          placeholder="Année"
          aria-label="Année (facultatif)"
          inputMode="numeric"
          className="w-24"
        />
      </div>

      {search.isError && <p className="text-sm text-destructive">{errorMessage(search.error)}</p>}

      {search.isFetching && !search.data && (
        <p className="flex items-center gap-2 text-sm text-muted-foreground">
          <LoaderCircle className="size-4 animate-spin" aria-hidden /> Recherche…
        </p>
      )}

      {search.data?.length === 0 && (
        <p className="text-sm text-muted-foreground">Aucun résultat. Essayez le titre original ou sans l’année.</p>
      )}

      {search.data && search.data.length > 0 && (
        <ul className="grid grid-cols-3 gap-3 sm:grid-cols-5 lg:grid-cols-6">
          {search.data.map((film) => (
            <li key={film.tmdbId}>
              <button
                type="button"
                disabled={disabled}
                onClick={() => onPick(film)}
                className="group w-full cursor-pointer space-y-2 rounded-lg p-1 text-left outline-none focus-visible:ring-[3px] focus-visible:ring-ring disabled:opacity-50"
              >
                <FilmPoster
                  path={film.posterPath}
                  title={film.title}
                  className="transition-transform duration-200 group-hover:-translate-y-1 group-hover:ring-primary"
                />
                <span className="block truncate text-sm font-medium">{film.title}</span>
                <span className="block text-xs text-muted-foreground">
                  {film.year ?? '—'}
                  {film.originalTitle !== film.title && ` · ${film.originalTitle}`}
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
