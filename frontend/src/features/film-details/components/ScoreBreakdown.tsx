import type { FilmDetails } from '@/lib/api/films'
import { reasonLabel } from '@/lib/labels'

const dimensionLabels: Record<string, string> = {
  genre: 'Genres',
  director: 'Réalisation',
  decade: 'Époque',
  country: 'Pays',
  runtime: 'Durée',
  quality: 'Note du public',
}

const formatPoints = (points: number) =>
  `${points > 0 ? '+' : points < 0 ? '−' : ''}${Math.abs(points).toLocaleString('fr-FR', { maximumFractionDigits: 0 })}`

/**
 * Détail du score : on part de 50 (neutre) et chaque axe ajoute ou retire des points.
 * Barres divergentes autour de zéro : ambre = ce qui me plaît, bleu = ce qui me plaît moins.
 */
export function ScoreBreakdown({ film }: { film: FilmDetails }) {
  if (film.profileIsEmpty) {
    return <p className="text-sm text-muted-foreground">Importez votre historique Letterboxd pour voir ce qui rapproche ce film de vos goûts.</p>
  }

  const rows = film.breakdown.filter((b) => Math.abs(b.points) >= 0.05 || b.dimension !== 'quality')
  const scale = Math.max(15, ...rows.map((r) => Math.abs(r.points)))

  return (
    <div className="space-y-4">
      <p className="text-sm text-muted-foreground">
        Point de départ 50 (neutre), puis chaque critère ajoute ou retire des points selon vos notes passées.
      </p>
      <ul className="space-y-3" aria-label="Contribution de chaque critère au score">
        {rows.map((row) => {
          const width = (Math.abs(row.points) / scale) * 50
          const positive = row.points >= 0
          const keys = row.keys.map((k) => reasonLabel(row.dimension, k.key)).join(', ')
          return (
            <li key={row.dimension} className="grid grid-cols-[minmax(0,9rem)_1fr_3rem] items-center gap-3 sm:grid-cols-[minmax(0,12rem)_1fr_3rem]">
              <div className="min-w-0">
                <p className="text-sm font-medium">{dimensionLabels[row.dimension] ?? row.dimension}</p>
                {keys && (
                  <p className="truncate text-xs text-muted-foreground" title={keys}>
                    {keys}
                  </p>
                )}
              </div>
              <div className="relative h-3" aria-hidden>
                <div className="absolute inset-y-[-4px] left-1/2 w-px bg-border" />
                <div
                  className="absolute inset-y-0 rounded-sm"
                  style={{
                    width: `${width}%`,
                    left: positive ? '50%' : `${50 - width}%`,
                    background: positive ? 'var(--chart-positive)' : 'var(--chart-negative)',
                  }}
                />
              </div>
              <span className="text-right text-sm tabular-nums">{formatPoints(row.points)}</span>
            </li>
          )
        })}
      </ul>
      <p className="flex justify-between border-t pt-3 text-sm">
        <span className="text-muted-foreground">Score final</span>
        <span className="font-semibold tabular-nums">{Math.round(film.score)} / 100</span>
      </p>
    </div>
  )
}
