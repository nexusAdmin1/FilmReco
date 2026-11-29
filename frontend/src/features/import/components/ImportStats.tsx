import { motion } from 'motion/react'

import { cn } from '@/lib/utils'

import type { ImportStatus } from '../types'

export function ImportStats({ status }: { status: ImportStatus }) {
  const tiles = [
    { label: 'Films importés', value: status.total },
    { label: 'Reconnus', value: status.matched, accent: true },
    { label: 'À vérifier', value: status.unmatched, warn: status.unmatched > 0 },
    { label: 'Écartés', value: status.ignored },
  ]

  return (
    <dl className="grid grid-cols-2 gap-4 sm:grid-cols-4">
      {tiles.map((tile, i) => (
        <motion.div
          key={tile.label}
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: i * 0.06 }}
          className="rounded-xl border bg-card px-5 py-4"
        >
          <dt className="text-xs tracking-wide text-muted-foreground uppercase">{tile.label}</dt>
          <dd
            className={cn(
              'mt-1 font-display text-4xl tabular-nums',
              tile.accent && 'text-primary',
              tile.warn && 'text-amber-300',
            )}
          >
            {tile.value}
          </dd>
        </motion.div>
      ))}
    </dl>
  )
}
