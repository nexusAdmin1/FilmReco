import { ArrowLeft, Star, UserRound } from 'lucide-react'
import { motion } from 'motion/react'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { FilmPoster } from '@/components/film/FilmPoster'
import { useFilmSheet } from '@/components/film/useFilmSheet'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'
import { posterUrl } from '@/lib/tmdb'

import { usePerson, type Person, type PersonSeenFilm } from '../api'

const formatRating = (r: number) => r.toLocaleString('fr-FR', { maximumFractionDigits: 1 })

/** Page d'un réalisateur ou d'un acteur : ce que j'ai vu de lui, et ce qu'il me reste à découvrir. */
export function PersonPage() {
  const { id: raw } = useParams()
  const id = raw && /^\d{1,9}$/.test(raw) ? Number(raw) : null
  const { data, isPending, isError, error } = usePerson(id)
  const navigate = useNavigate()

  return (
    <>
      <Button variant="ghost" size="sm" className="mb-6 -ml-3" onClick={() => navigate(-1)}>
        <ArrowLeft aria-hidden /> Retour
      </Button>
      {id === null ? (
        <p className="text-destructive">Cette personne n’existe pas.</p>
      ) : isPending ? (
        <div className="space-y-8">
          <div className="flex gap-6">
            <Skeleton className="size-32 rounded-full" />
            <div className="flex-1 space-y-3">
              <Skeleton className="h-12 w-1/2" />
              <Skeleton className="h-20 w-full" />
            </div>
          </div>
          <FilmGridSkeleton />
        </div>
      ) : isError ? (
        <p className="text-destructive">{errorMessage(error)}</p>
      ) : (
        <PersonContent person={data} />
      )}
    </>
  )
}

function PersonContent({ person }: { person: Person }) {
  const directing = person.department === 'directing'
  const photo = posterUrl(person.profilePath, 'w342')
  const meta = [directing ? 'Réalisation' : 'Interprétation', bornLabel(person.birthday, person.placeOfBirth)].filter(Boolean).join(' · ')

  return (
    <div className="space-y-12">
      <header className="flex flex-col gap-6 sm:flex-row sm:items-start">
        <div className="grid size-32 shrink-0 place-items-center overflow-hidden rounded-full bg-muted ring-1 ring-border sm:size-40">
          {photo ? <img src={photo} alt="" className="size-full object-cover" /> : <UserRound className="size-12 text-muted-foreground" aria-hidden />}
        </div>
        <div className="min-w-0 space-y-3">
          <p className="text-xs font-medium tracking-[0.2em] text-primary uppercase">{meta}</p>
          <h1 className="font-display text-5xl leading-none tracking-tight sm:text-6xl">{person.name}</h1>
          <p className="text-muted-foreground">
            Vous avez vu <strong className="text-foreground">{person.seen.length}</strong> de ses {person.filmCount} films
            {person.myAverageRating != null && (
              <>
                {' '}· votre moyenne <Star className="inline size-3.5 fill-primary text-primary" aria-hidden />{' '}
                <span className="text-foreground tabular-nums">{formatRating(person.myAverageRating)}</span>
              </>
            )}
          </p>
          {person.biography && <Biography text={person.biography} />}
        </div>
      </header>

      {person.seen.length > 0 && (
        <section className="space-y-4">
          <h2 className="font-display text-3xl">Déjà vus</h2>
          <SeenList films={person.seen} directing={directing} />
        </section>
      )}

      <section className="space-y-4">
        <h2 className="font-display text-3xl">À découvrir</h2>
        {person.toDiscover.length === 0 ? (
          <p className="text-muted-foreground">Vous avez tout vu. Chapeau.</p>
        ) : (
          <>
            <p className="text-sm text-muted-foreground">Ses films que vous n’avez pas vus, du plus au moins fait pour vous.</p>
            <FilmGrid films={person.toDiscover} />
          </>
        )}
      </section>
    </div>
  )
}

/** La biographie est du texte brut (jamais interprétée comme du HTML), repliée au-delà de quelques lignes. */
function Biography({ text }: { text: string }) {
  const [open, setOpen] = useState(false)
  const long = text.length > 400
  return (
    <div className="max-w-3xl">
      <p className={`text-sm leading-relaxed whitespace-pre-line text-muted-foreground ${!open && long ? 'line-clamp-4' : ''}`}>{text}</p>
      {long && (
        <button type="button" onClick={() => setOpen((o) => !o)} className="mt-1 text-sm text-primary underline-offset-4 hover:underline">
          {open ? 'Réduire' : 'Lire la suite'}
        </button>
      )}
    </div>
  )
}

function SeenList({ films, directing }: { films: PersonSeenFilm[]; directing: boolean }) {
  const { open } = useFilmSheet()
  return (
    <ul className="grid grid-cols-3 gap-4 sm:grid-cols-5 lg:grid-cols-8">
      {films.map((film, i) => (
        <motion.li key={film.tmdbId} initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.03 * i }}>
          <button type="button" onClick={() => open(film.tmdbId)} className="group w-full space-y-1.5 text-left">
            <FilmPoster path={film.posterPath} title={film.title} className="transition-transform group-hover:-translate-y-0.5" />
            <p className="truncate text-xs font-medium" title={film.title}>
              {film.title}
            </p>
            <p className="flex items-center gap-1 truncate text-xs text-muted-foreground">
              {film.year ?? '—'}
              {film.myRating != null && (
                <>
                  {' '}· <Star className="size-3 fill-primary text-primary" aria-hidden />
                  <span className="tabular-nums">{formatRating(film.myRating)}</span>
                </>
              )}
            </p>
            {!directing && film.role && <p className="truncate text-xs text-muted-foreground italic">{film.role}</p>}
          </button>
        </motion.li>
      ))}
    </ul>
  )
}

function bornLabel(birthday: string | null, place: string | null) {
  const year = birthday?.slice(0, 4)
  if (!year && !place) return null
  return ['Né(e)', year && `en ${year}`, place && `à ${place}`].filter(Boolean).join(' ')
}
