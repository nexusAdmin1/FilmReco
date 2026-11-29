import { MonitorPlay } from 'lucide-react'
import { Link } from 'react-router'

import { useOnlyMyPlatforms } from '@/lib/preferences'
import { usePlatforms } from '@/lib/queries/films'
import { cn } from '@/lib/utils'

/** Interrupteur « Dispo sur mes plateformes », partagé par les listes de films. */
export function PlatformsToggle() {
  const [onlyMine, setOnlyMine] = useOnlyMyPlatforms()
  const { data } = usePlatforms()
  const count = data?.selected.length ?? 0

  if (data && count === 0) {
    return (
      <Link
        to="/plateformes"
        className="inline-flex items-center gap-2 rounded-full border px-3 py-1.5 text-sm text-muted-foreground transition-colors hover:border-primary/60 hover:text-foreground"
      >
        <MonitorPlay className="size-4" aria-hidden /> Choisir mes plateformes
      </Link>
    )
  }

  return (
    <button
      type="button"
      role="switch"
      aria-checked={onlyMine}
      onClick={() => setOnlyMine(!onlyMine)}
      className={cn(
        'inline-flex items-center gap-2.5 rounded-full border px-3 py-1.5 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
        onlyMine ? 'border-primary/70 bg-primary/10 text-foreground' : 'text-muted-foreground hover:text-foreground',
      )}
    >
      <span className={cn('relative h-4 w-7 rounded-full transition-colors', onlyMine ? 'bg-primary' : 'bg-muted')}>
        <span
          className={cn(
            'absolute top-0.5 left-0.5 size-3 rounded-full bg-background transition-transform',
            onlyMine && 'translate-x-3',
          )}
        />
      </span>
      Dispo sur mes plateformes{count > 0 && <span className="text-muted-foreground"> ({count})</span>}
    </button>
  )
}
