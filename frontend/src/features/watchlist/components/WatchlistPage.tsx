import { Compass, RefreshCw } from 'lucide-react'
import { Link } from 'react-router'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { errorMessage } from '@/lib/api/client'
import { filmCount } from '@/lib/labels'
import { useOnlyMyPlatforms } from '@/lib/preferences'
import { useWatchlist } from '@/lib/queries/films'

export function WatchlistPage() {
  const { data, isPending, isError, error, refetch } = useWatchlist()
  const [onlyMine] = useOnlyMyPlatforms()

  return (
    <>
      <PageHeader
        eyebrow="À voir"
        title="Ma watchlist."
        description="Votre watchlist Letterboxd et les films mis de côté ici, du plus au moins fait pour vous."
      />

      <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
        <p className="text-sm text-muted-foreground">{data ? filmCount(data.length) : ' '}</p>
        <PlatformsToggle />
      </div>

      {isPending ? (
        <FilmGridSkeleton />
      ) : isError ? (
        <div className="space-y-4">
          <p className="text-destructive">{errorMessage(error)}</p>
          <Button variant="outline" onClick={() => refetch()}>
            <RefreshCw aria-hidden /> Réessayer
          </Button>
        </div>
      ) : data.length === 0 ? (
        <div className="space-y-4">
          <p className="text-muted-foreground">
            {onlyMine
              ? 'Aucun film de votre watchlist n’est inclus dans vos abonnements en ce moment.'
              : 'Rien à voir pour l’instant. Ajoutez des films avec le bouton « À voir » sur une suggestion ou une fiche.'}
          </p>
          {!onlyMine && (
            <Button asChild variant="outline">
              <Link to="/suggestions">
                <Compass aria-hidden /> Voir les suggestions
              </Link>
            </Button>
          )}
        </div>
      ) : (
        <FilmGrid films={data} />
      )}
    </>
  )
}
