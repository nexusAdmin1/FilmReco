import { Star } from 'lucide-react'
import { Dialog } from 'radix-ui'
import { Fragment } from 'react'
import { Link } from 'react-router'

import { FilmPoster } from '@/components/film/FilmPoster'
import { MarkButtons } from '@/components/film/MarkButtons'
import { StarRating } from '@/components/film/StarRating'
import { Badge } from '@/components/ui/badge'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'
import type { FilmDetails } from '@/lib/api/films'
import { countryName, formatRating, formatRuntime } from '@/lib/labels'
import { useFilmDetails, useMarkFilm } from '@/lib/queries/films'
import { posterUrl } from '@/lib/tmdb'

import { Availability } from './Availability'
import { CastList } from './CastList'
import { ScoreBreakdown } from './ScoreBreakdown'
import { Section } from './Section'
import { SimilarFilms } from './SimilarFilms'
import { Trailer } from './Trailer'

export function FilmDetailsContent({ filmId }: { filmId: number }) {
  const { data: film, isPending, isError, error } = useFilmDetails(filmId)

  if (isPending) {
    return (
      <div className="space-y-6 p-6">
        <Dialog.Title className="sr-only">Chargement de la fiche</Dialog.Title>
        <div className="flex gap-5">
          <Skeleton className="aspect-[2/3] w-32 rounded-md" />
          <div className="flex-1 space-y-3">
            <Skeleton className="h-9 w-3/4" />
            <Skeleton className="h-4 w-1/2" />
            <Skeleton className="h-8 w-2/3" />
          </div>
        </div>
        <Skeleton className="h-24" />
        <Skeleton className="h-40" />
      </div>
    )
  }

  if (isError) {
    return (
      <div className="p-6">
        <Dialog.Title className="font-display text-3xl">Fiche indisponible</Dialog.Title>
        <p className="mt-2 text-destructive">{errorMessage(error)}</p>
      </div>
    )
  }

  return (
    <article>
      <Hero film={film} />
      <div className="space-y-10 px-6 pb-12">
        {film.overview && <p className="leading-relaxed text-muted-foreground">{film.overview}</p>}
        {film.trailerYoutubeKey && (
          <Section title="Bande-annonce">
            <Trailer youtubeKey={film.trailerYoutubeKey} title={film.title} />
          </Section>
        )}
        <Section title="Où le regarder">
          <Availability availability={film.availability} />
        </Section>
        <Section title="Pourquoi ce score">
          <ScoreBreakdown film={film} />
        </Section>
        {film.cast.length > 0 && (
          <Section title="Casting">
            <CastList cast={film.cast} />
          </Section>
        )}
        <Section title="Dans la même veine">
          <SimilarFilms filmId={film.tmdbId} />
        </Section>
      </div>
    </article>
  )
}

function Hero({ film }: { film: FilmDetails }) {
  const backdrop = posterUrl(film.backdropPath, 'w780')
  const meta = [film.year, formatRuntime(film.runtimeMinutes), film.countries.map(countryName).join(', ')]
    .filter(Boolean)
    .join(' · ')

  return (
    <header className="relative">
      <div className="h-40 overflow-hidden bg-gradient-to-br from-primary/25 via-card to-background sm:h-52">
        {backdrop && <img src={backdrop} alt="" className="size-full object-cover opacity-50" />}
      </div>
      <div className="absolute inset-x-0 top-0 h-40 bg-gradient-to-b from-transparent to-background sm:h-52" />

      <div className="relative -mt-20 flex gap-5 px-6 sm:-mt-24">
        <FilmPoster path={film.posterPath} title={film.title} size="w342" className="w-28 shrink-0 shadow-xl sm:w-36" />
        <div className="min-w-0 flex-1 space-y-2 pt-14 sm:pt-20">
          <Dialog.Title className="font-display text-3xl leading-tight sm:text-4xl">{film.title}</Dialog.Title>
          {film.originalTitle !== film.title && <p className="text-sm text-muted-foreground italic">{film.originalTitle}</p>}
          <p className="text-sm text-muted-foreground">{meta}</p>
          {film.directorPeople.length > 0 ? (
            <p className="text-sm">
              Réalisé par{' '}
              {film.directorPeople.map((person, i) => (
                <Fragment key={person.id}>
                  {i > 0 && ', '}
                  <Link
                    to={`/personne/${person.id}`}
                    className="underline decoration-primary/40 underline-offset-4 transition-colors hover:decoration-primary"
                  >
                    {person.name}
                  </Link>
                </Fragment>
              ))}
            </p>
          ) : (
            film.directors.length > 0 && <p className="text-sm">Réalisé par {film.directors.join(', ')}</p>
          )}
        </div>
      </div>

      <div className="space-y-5 px-6 pt-5 pb-8">
        {film.tagline && <p className="font-display text-xl text-primary italic">« {film.tagline} »</p>}
        <div className="flex flex-wrap items-center gap-2">
          <ScorePill score={film.score} profileIsEmpty={film.profileIsEmpty} />
          {film.voteAverage != null && (
            <span className="flex items-center gap-1 text-sm text-muted-foreground">
              <Star className="size-3.5" aria-hidden /> {formatRating(film.voteAverage)}/10 sur TMDB
            </span>
          )}
          {film.genres.map((g) => (
            <Badge key={g} variant="secondary">
              {g}
            </Badge>
          ))}
        </div>
        <LibraryState film={film} />
      </div>
    </header>
  )
}

function ScorePill({ score, profileIsEmpty }: { score: number; profileIsEmpty: boolean }) {
  if (profileIsEmpty) return null
  return (
    <span className="rounded-full bg-primary px-3 py-1 text-sm font-semibold text-primary-foreground tabular-nums">
      {Math.round(score)} % d’affinité
    </span>
  )
}

/** Ce que je sais déjà du film + les actions (à voir / déjà vu / pas pour moi). */
function LibraryState({ film }: { film: FilmDetails }) {
  const { library } = film
  const markFilm = useMarkFilm()

  return (
    <div className="space-y-3 rounded-xl border bg-card/60 p-4">
      {library.watchedOnLetterboxd && (
        <p className="text-sm">
          Vu sur Letterboxd
          {library.letterboxdRating != null && <> · noté {formatRating(library.letterboxdRating)} / 5</>}
        </p>
      )}
      {!library.watchedOnLetterboxd && library.inLetterboxdWatchlist && (
        <p className="text-sm text-muted-foreground">Dans votre watchlist Letterboxd.</p>
      )}
      <MarkButtons film={film} mark={library.mark} hideSeen={library.watchedOnLetterboxd} />
      {library.mark === 'seen' && (
        <div className="flex flex-wrap items-center gap-3 text-sm text-muted-foreground">
          <span>Votre note :</span>
          <StarRating
            value={library.markRating}
            disabled={markFilm.isPending}
            onChange={(rating) => markFilm.mutate({ film, mark: 'seen', rating, previous: 'seen', silent: true })}
          />
          <span className="text-xs">Elle compte dans votre profil, comme une note Letterboxd.</span>
        </div>
      )}
      {library.mark === 'notInterested' && (
        <p className="text-xs text-muted-foreground">Ce film ne vous sera plus proposé.</p>
      )}
    </div>
  )
}
