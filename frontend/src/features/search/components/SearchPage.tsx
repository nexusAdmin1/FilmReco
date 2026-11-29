import { LoaderCircle } from 'lucide-react'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { PageHeader } from '@/components/layout/PageHeader'
import { errorMessage } from '@/lib/api/client'
import { cn } from '@/lib/utils'

import { useSearchCriteria, useSearchResults } from '../hooks/useSearch'
import { SearchFilters } from './SearchFilters'

export function SearchPage() {
  const [criteria, setCriteria] = useSearchCriteria()
  const results = useSearchResults(criteria)

  return (
    <>
      <PageHeader
        eyebrow="Recherche"
        title="Chercher par critères."
        description="Genre, décennie, pays, durée : les films que vous n’avez pas vus, triés par affinité avec vos goûts."
      />

      <div className="sticky top-16 z-30 -mx-6 mb-8 border-b bg-background/80 px-6 py-4 backdrop-blur-xl">
        <SearchFilters criteria={criteria} onChange={setCriteria} />
      </div>

      {results.isPending ? (
        <FilmGridSkeleton />
      ) : results.isError ? (
        <p className="text-destructive">{errorMessage(results.error)}</p>
      ) : results.data.length === 0 ? (
        <div className="space-y-4">
          <p className="text-muted-foreground">Aucun film non vu ne correspond. Essayez d’élargir les critères.</p>
          <PlatformsToggle />
        </div>
      ) : (
        <div className={cn('space-y-4 transition-opacity', results.isPlaceholderData && 'opacity-60')}>
          <div className="flex flex-wrap items-center justify-between gap-4">
            <p className="flex items-center gap-2 text-sm text-muted-foreground" aria-live="polite">
              {results.isFetching && <LoaderCircle className="size-4 animate-spin" aria-hidden />}
              {results.data.length} films, du plus proche de vos goûts au moins proche.
            </p>
            <PlatformsToggle />
          </div>
          <FilmGrid films={results.data} />
        </div>
      )}
    </>
  )
}
