import { motion } from 'motion/react'

import { cn } from '@/lib/utils'

interface Column {
  key: string
  label: string
  value: number
  tooltip: string
}

interface ColumnChartProps {
  columns: Column[]
  ariaLabel: string
  height?: number
}

/** Histogramme vertical à une seule série (une couleur), avec infobulle au survol. */
export function ColumnChart({ columns, ariaLabel, height = 140 }: ColumnChartProps) {
  const max = Math.max(...columns.map((c) => c.value), 1)

  return (
    <figure aria-label={ariaLabel}>
      <div className="flex items-end gap-[2px] border-b" style={{ height }}>
        {columns.map((c, i) => (
          <div key={c.key} className="group relative flex h-full flex-1 items-end justify-center">
            <motion.div
              initial={{ height: 0 }}
              animate={{ height: `${(c.value / max) * 100}%` }}
              transition={{ delay: 0.03 * i, duration: 0.5, ease: 'easeOut' }}
              className="w-full max-w-10 rounded-t-[4px] bg-chart-bar/85 transition-colors group-hover:bg-chart-bar"
            />
            <div
              role="tooltip"
              className={cn(
                'pointer-events-none absolute bottom-full z-10 mb-2 hidden rounded-md border bg-popover px-2 py-1 text-xs whitespace-nowrap text-popover-foreground shadow-md group-hover:block',
                // L'infobulle reste dans le graphique : alignée à gauche au début, à droite à la fin.
                i < columns.length / 3 ? 'left-0' : i >= (columns.length * 2) / 3 ? 'right-0' : 'left-1/2 -translate-x-1/2',
              )}
            >
              {c.tooltip}
            </div>
            {/* Zone de survol plus large que la barre */}
            <span className="absolute inset-0" aria-hidden />
          </div>
        ))}
      </div>
      <div className="mt-2 flex gap-[2px]">
        {columns.map((c) => (
          <span key={c.key} className="flex-1 text-center text-[11px] text-muted-foreground tabular-nums">
            {c.label}
          </span>
        ))}
      </div>
      <table className="sr-only">
        <tbody>
          {columns.map((c) => (
            <tr key={c.key}>
              <th>{c.label}</th>
              <td>{c.value}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}
