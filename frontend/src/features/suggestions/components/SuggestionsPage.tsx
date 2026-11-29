import { RefreshCw, Upload } from 'lucide-react'
import { motion } from 'motion/react'
import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { errorMessage } from '@/lib/api/client'
import type { RankedFilm } from '@/lib/api/films'
import { countryName } from '@/lib/labels'
import { cn } from '@/lib/utils'

import { useHiddenGems, useNewReleases, useSuggestions } from '../hooks/useSuggestions'

const tabs = [
  { id: 'pour-vous', label: 'Pour vous', title: 'Ce soir, on regarde quoi ?', description: 'Des films que vous n’avez pas vus, proches de vos coups de cœur et de vos genres préférés, classés par affinité.' },
  { id: 'pepites', label: 'Pépites', title: 'Sortez de vos habitudes.', description: 'Des films très bien notés dans des genres et des pays que vous regardez peu. La sélection change chaque semaine.' },
  { id: 'nouveautes', label: 'Nouveautés', title: 'Tout juste sortis.', description: 'Les films sortis ces cinq derniers mois, classés selon vos goûts.' },
] as const

type TabId = (typeof tabs)[number]['id']

export function SuggestionsPage() {
  const [params, setParams] = useSearchParams()
  const current: TabId = tabs.find((t) => t.id === params.get('vue'))?.id ?? 'pour-vous'
  const tab = tabs.find((t) => t.id === current)!

  function select(id: TabId) {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        if (id === 'pour-vous') next.delete('vue')
        else next.set('vue', id)
        return next
      },
      { preventScrollReset: true },
    )
  }

  return (
    <>
      <PageHeader eyebrow="Suggestions" title={tab.title} description={tab.description} />

      <div role="tablist" aria-label="Type de suggestions" className="mb-8 inline-flex rounded-lg border bg-card/60 p-1">
        {tabs.map((t) => (
          <button
            key={t.id}
            type="button"
            role="tab"
            aria-selected={t.id === current}
            onClick={() => select(t.id)}
            className={cn(
              'relative rounded-md px-4 py-1.5 text-sm transition-colors',
              t.id === current ? 'text-primary-foreground' : 'text-muted-foreground hover:text-foreground',
            )}
          >
            {t.id === current && (
              <motion.span layoutId="suggestions-tab" className="absolute inset-0 rounded-md bg-primary" transition={{ type: 'spring', stiffness: 500, damping: 40 }} />
            )}
            <span className="relative">{t.label}</span>
          </button>
        ))}
      </div>

      <div role="tabpanel">
        {current === 'pour-vous' && <ForYou />}
        {current === 'pepites' && <Gems />}
        {current === 'nouveautes' && <NewReleases />}
      </div>
    </>
  )
}

function ForYou() {
  const query = useSuggestions()
  return (
    <ListState query={query} profileIsEmpty={query.data?.profileIsEmpty} films={query.data?.films}>
      le chiffre indique l’affinité avec votre profil (sur 100). Cliquez sur un film pour sa fiche.
    </ListState>
  )
}

function Gems() {
  const query = useHiddenGems()
  const explored = [...(query.data?.genres ?? []), ...(query.data?.countries ?? []).map(countryName)]
  return (
    <ListState query={query} profileIsEmpty={query.data?.profileIsEmpty} films={query.data?.films}>
      {explored.length > 0 ? <>cette semaine : {explored.join(', ')}.</> : null}
    </ListState>
  )
}

function NewReleases() {
  const query = useNewReleases()
  return (
    <ListState query={query} films={query.data}>
      triés par affinité avec votre profil.
    </ListState>
  )
}

interface ListStateProps {
  query: { isPending: boolean; isError: boolean; error: unknown; isFetching: boolean; refetch: () => unknown }
  films: RankedFilm[] | undefined
  profileIsEmpty?: boolean
  /** Précision affichée après le nombre de films. */
  children?: ReactNode
}

function ListState({ query, films, profileIsEmpty, children }: ListStateProps) {
  if (query.isPending) {
    return (
      <>
        <p className="mb-6 text-sm text-muted-foreground">Recherche des films faits pour vous…</p>
        <FilmGridSkeleton />
      </>
    )
  }

  if (query.isError || !films) {
    return (
      <div className="space-y-4">
        <p className="text-destructive">{errorMessage(query.error)}</p>
        <Button variant="outline" onClick={() => query.refetch()}>
          <RefreshCw aria-hidden /> Réessayer
        </Button>
      </div>
    )
  }

  if (profileIsEmpty) {
    return (
      <div className="space-y-4">
        <p className="text-muted-foreground">Importez d’abord votre historique Letterboxd pour recevoir des suggestions.</p>
        <Button asChild>
          <Link to="/import">
            <Upload aria-hidden /> Importer
          </Link>
        </Button>
      </div>
    )
  }

  if (films.length === 0) {
    return (
      <div className="space-y-4">
        <p className="text-muted-foreground">
          Rien à proposer pour l’instant : élargissez vos plateformes ou notez quelques films de plus sur Letterboxd.
        </p>
        <PlatformsToggle />
      </div>
    )
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <p className="text-sm text-muted-foreground">
          {films.length} films{children ? <> · {children}</> : null}
        </p>
        <div className="flex items-center gap-2">
          <PlatformsToggle />
          <Button variant="ghost" size="sm" onClick={() => query.refetch()} disabled={query.isFetching}>
            <RefreshCw className={query.isFetching ? 'animate-spin' : undefined} aria-hidden /> Actualiser
          </Button>
        </div>
      </div>
      <FilmGrid films={films} />
    </div>
  )
}
