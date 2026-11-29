import { motion } from 'motion/react'

import { cn } from '@/lib/utils'

import { filmCount, formatRating } from '../labels'
import type { TasteWeight } from '../types'

interface AffinityListProps {
  weights: TasteWeight[]
  label?: (key: string) => string
  emptyText?: string
}

/**
 * Liste de valeurs avec une barre divergente centrée sur 0 :
 * à droite (ambre) ce que vous aimez plus que votre moyenne, à gauche (bleu) ce que vous aimez moins.
 * L'échelle est relative à la plus forte affinité de la liste.
 */
export function AffinityList({ weights, label = (k) => k, emptyText = 'Pas encore assez de films.' }: AffinityListProps) {
  if (weights.length === 0) {
    return <p className="text-sm text-muted-foreground">{emptyText}</p>
  }

  const max = Math.max(...weights.map((w) => Math.abs(w.affinity)), 0.01)

  return (
    <ul className="space-y-3">
      {weights.map((w, i) => {
        const share = (Math.abs(w.affinity) / max) * 50
        const positive = w.affinity >= 0
        const name = label(w.key)
        return (
          <li
            key={w.key}
            className="group grid grid-cols-[minmax(0,9rem)_1fr] items-center gap-4 sm:grid-cols-[minmax(0,11rem)_1fr]"
            title={`${name} : ${filmCount(w.filmCount)}, note moyenne ${formatRating(w.averageRating)}`}
          >
            <div className="min-w-0">
              <p className="truncate text-sm font-medium">{name}</p>
              <p className="text-xs text-muted-foreground tabular-nums">
                {filmCount(w.filmCount)}
                {w.averageRating != null && <> · ★ {formatRating(w.averageRating)}</>}
              </p>
            </div>
            <div className="relative h-2" aria-hidden>
              <div className="absolute inset-y-[-4px] left-1/2 w-px bg-border" />
              <motion.div
                initial={{ width: 0 }}
                animate={{ width: `${share}%` }}
                transition={{ delay: 0.03 * i, duration: 0.5, ease: 'easeOut' }}
                className={cn(
                  'absolute inset-y-0 transition-opacity group-hover:opacity-80',
                  positive
                    ? 'left-1/2 rounded-r-[4px] bg-chart-positive'
                    : 'right-1/2 rounded-l-[4px] bg-chart-negative',
                )}
              />
            </div>
          </li>
        )
      })}
    </ul>
  )
}
