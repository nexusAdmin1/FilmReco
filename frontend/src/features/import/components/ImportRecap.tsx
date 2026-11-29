import { CheckCircle2 } from 'lucide-react'
import { motion } from 'motion/react'

import type { components } from '@/lib/api/schema'
import { filmCount } from '@/lib/labels'

type ImportSummary = components['schemas']['ImportSummary']

/** Bilan d'un réimport : ce qui a changé depuis le précédent export. */
export function ImportRecap({ summary }: { summary: ImportSummary }) {
  if (summary.isFirstImport) return null

  const lines = [
    summary.newlyWatched > 0 && `${filmCount(summary.newlyWatched)} vu${summary.newlyWatched > 1 ? 's' : ''} depuis la dernière fois`,
    summary.newRatings > 0 && `${summary.newRatings} note${summary.newRatings > 1 ? 's' : ''} nouvelle${summary.newRatings > 1 ? 's' : ''} ou modifiée${summary.newRatings > 1 ? 's' : ''}`,
    summary.addedToWatchlist > 0 && `${filmCount(summary.addedToWatchlist)} ajouté${summary.addedToWatchlist > 1 ? 's' : ''} à la watchlist`,
    summary.removedFromWatchlist > 0 && `${filmCount(summary.removedFromWatchlist)} sorti${summary.removedFromWatchlist > 1 ? 's' : ''} de la watchlist`,
  ].filter(Boolean)

  return (
    <motion.div
      role="status"
      initial={{ opacity: 0, y: -6 }}
      animate={{ opacity: 1, y: 0 }}
      className="flex gap-3 rounded-xl border border-primary/40 bg-primary/5 p-4 text-sm"
    >
      <CheckCircle2 className="mt-0.5 size-5 shrink-0 text-primary" aria-hidden />
      <div className="space-y-1">
        <p className="font-medium">Export mis à jour.</p>
        {lines.length === 0 ? (
          <p className="text-muted-foreground">Rien de nouveau depuis le dernier import.</p>
        ) : (
          <ul className="list-disc space-y-0.5 pl-4 text-muted-foreground">
            {lines.map((line) => (
              <li key={line as string}>{line}</li>
            ))}
          </ul>
        )}
        <p className="text-muted-foreground">Votre profil et vos suggestions tiennent compte des changements.</p>
      </div>
    </motion.div>
  )
}
