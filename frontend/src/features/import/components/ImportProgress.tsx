import { LoaderCircle } from 'lucide-react'

import { Card, CardContent } from '@/components/ui/card'
import { Progress } from '@/components/ui/progress'

import type { ImportStatus } from '../types'

/** Barre de progression du rapprochement TMDB, mise à jour par polling. */
export function ImportProgress({ status }: { status: ImportStatus }) {
  const done = status.total - status.pending
  const percent = status.total === 0 ? 0 : Math.round((done / status.total) * 100)

  return (
    <Card>
      <CardContent className="space-y-4">
        <div className="flex items-center gap-3">
          <LoaderCircle className="size-5 animate-spin text-primary" aria-hidden />
          <p className="font-medium">Recherche de vos films dans TMDB…</p>
          <span className="ml-auto text-sm text-muted-foreground tabular-nums">
            {done} / {status.total}
          </span>
        </div>
        <Progress value={percent} aria-label="Progression du rapprochement" />
        <p className="text-sm text-muted-foreground">
          Vous pouvez quitter cette page : le traitement continue sur le serveur.
        </p>
      </CardContent>
    </Card>
  )
}
