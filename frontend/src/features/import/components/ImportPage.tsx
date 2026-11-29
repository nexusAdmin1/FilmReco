import { ArrowRight } from 'lucide-react'
import { Link } from 'react-router'

import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'

import { useImportStatus, useLastImportSummary } from '../hooks/queries'
import { ImportDropzone } from './ImportDropzone'
import { ImportProgress } from './ImportProgress'
import { ImportRecap } from './ImportRecap'
import { ImportStats } from './ImportStats'
import { UnmatchedList } from './UnmatchedList'

export function ImportPage() {
  const { data: status, isPending } = useImportStatus()
  const lastImport = useLastImportSummary()

  const hasLibrary = (status?.total ?? 0) > 0
  const matching = (status?.pending ?? 0) > 0

  return (
    <>
      <PageHeader
        eyebrow="Import"
        title="Votre historique Letterboxd."
        description="Déposez le ZIP exporté depuis Letterboxd. Chaque film est rapproché de sa fiche TMDB pour calculer votre profil."
      />

      {isPending ? (
        <Skeleton className="h-48 w-full" />
      ) : !hasLibrary ? (
        <ImportDropzone />
      ) : (
        <div className="space-y-10">
          {lastImport && <ImportRecap summary={lastImport} />}
          {matching && status ? <ImportProgress status={status} /> : status && <ImportStats status={status} />}

          {!matching && (
            <>
              <UnmatchedList />
              <div className="flex flex-col gap-6 sm:flex-row sm:items-center">
                <div className="flex-1">
                  <ImportDropzone compact />
                </div>
                <Button asChild size="lg">
                  <Link to="/">
                    Voir mon profil <ArrowRight aria-hidden />
                  </Link>
                </Button>
              </div>
            </>
          )}
        </div>
      )}
    </>
  )
}
