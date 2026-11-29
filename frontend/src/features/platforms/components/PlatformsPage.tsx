import { Check, RefreshCw } from 'lucide-react'
import { motion } from 'motion/react'

import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'
import type { WatchProvider } from '@/lib/api/films'
import { usePlatforms, useSetPlatforms } from '@/lib/queries/films'
import { posterUrl } from '@/lib/tmdb'
import { cn } from '@/lib/utils'

const SHOWN = 24

export function PlatformsPage() {
  const { data, isPending, isError, error, refetch } = usePlatforms()
  const save = useSetPlatforms()

  const selected = new Set(save.variables ?? data?.selected ?? [])

  function toggle(id: number) {
    const next = new Set(selected)
    if (next.has(id)) next.delete(id)
    else next.add(id)
    save.mutate([...next])
  }

  return (
    <>
      <PageHeader
        eyebrow="Plateformes"
        title="Vos abonnements."
        description="Cochez vos plateformes : l’interrupteur « Dispo sur mes plateformes » ne gardera que les films inclus dans vos abonnements."
      />

      {isPending ? (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
          {Array.from({ length: 8 }, (_, i) => (
            <Skeleton key={i} className="h-16 rounded-xl" />
          ))}
        </div>
      ) : isError ? (
        <div className="space-y-4">
          <p className="text-destructive">{errorMessage(error)}</p>
          <Button variant="outline" onClick={() => refetch()}>
            <RefreshCw aria-hidden /> Réessayer
          </Button>
        </div>
      ) : data.available.length === 0 ? (
        <p className="text-muted-foreground">La liste des plateformes est indisponible pour le moment (TMDB injoignable).</p>
      ) : (
        <div className="space-y-4">
          <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
            {data.available.slice(0, SHOWN).map((provider, i) => (
              <PlatformTile
                key={provider.id}
                provider={provider}
                index={i}
                checked={selected.has(provider.id)}
                onToggle={() => toggle(provider.id)}
              />
            ))}
          </ul>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {save.isPending
              ? 'Enregistrement…'
              : save.isError
                ? errorMessage(save.error)
                : `${selected.size} plateforme${selected.size > 1 ? 's' : ''} choisie${selected.size > 1 ? 's' : ''}. Disponibilités fournies par JustWatch.`}
          </p>
        </div>
      )}
    </>
  )
}

interface PlatformTileProps {
  provider: WatchProvider
  checked: boolean
  index: number
  onToggle: () => void
}

function PlatformTile({ provider, checked, index, onToggle }: PlatformTileProps) {
  const logo = posterUrl(provider.logoPath, 'w92')
  return (
    <motion.li initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: Math.min(index, 16) * 0.02 }}>
      <button
        type="button"
        role="checkbox"
        aria-checked={checked}
        onClick={onToggle}
        className={cn(
          'flex w-full items-center gap-3 rounded-xl border bg-card p-3 text-left text-sm transition-colors',
          'hover:border-primary/60 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
          checked && 'border-primary bg-primary/10',
        )}
      >
        <span className="grid size-10 shrink-0 place-items-center overflow-hidden rounded-lg bg-muted font-semibold">
          {logo ? <img src={logo} alt="" loading="lazy" className="size-full object-cover" /> : provider.name.slice(0, 1)}
        </span>
        <span className="min-w-0 flex-1 font-medium">{provider.name}</span>
        <span
          className={cn(
            'grid size-5 shrink-0 place-items-center rounded-full border transition-colors',
            checked ? 'border-primary bg-primary text-primary-foreground' : 'border-muted-foreground/40',
          )}
        >
          {checked && <Check className="size-3.5" aria-hidden />}
        </span>
      </button>
    </motion.li>
  )
}
