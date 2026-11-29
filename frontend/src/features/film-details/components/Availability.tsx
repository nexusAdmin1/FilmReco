import { ExternalLink, Settings2 } from 'lucide-react'
import { Link } from 'react-router'

import type { components } from '@/lib/api/schema'
import type { WatchProvider } from '@/lib/api/films'
import { usePlatforms } from '@/lib/queries/films'
import { posterUrl } from '@/lib/tmdb'
import { cn } from '@/lib/utils'

type WatchAvailability = components['schemas']['WatchAvailability']

/** Où voir le film en France : abonnement, location, achat (données JustWatch via TMDB). */
export function Availability({ availability }: { availability: WatchAvailability }) {
  const { data: platforms } = usePlatforms()
  const mine = new Set(platforms?.selected ?? [])
  const groups = [
    { label: 'Avec un abonnement', providers: availability.subscription },
    { label: 'En location', providers: availability.rent },
    { label: 'À l’achat', providers: availability.buy },
  ].filter((g) => g.providers.length > 0)

  if (groups.length === 0) {
    return <p className="text-sm text-muted-foreground">Aucune offre de streaming connue en France pour l’instant.</p>
  }

  const onMine = availability.subscription.some((p) => mine.has(p.id))

  return (
    <div className="space-y-4">
      {mine.size > 0 && (
        <p className={cn('text-sm', onMine ? 'text-primary' : 'text-muted-foreground')}>
          {onMine ? 'Disponible sur une de vos plateformes.' : 'Pas inclus dans vos abonnements.'}
        </p>
      )}
      {groups.map((group) => (
        <div key={group.label} className="space-y-2">
          <p className="text-sm text-muted-foreground">{group.label}</p>
          <ul className="flex flex-wrap gap-2">
            {group.providers.map((p) => (
              <ProviderChip key={p.id} provider={p} highlighted={group.providers === availability.subscription && mine.has(p.id)} />
            ))}
          </ul>
        </div>
      ))}
      <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-muted-foreground">
        {availability.link && (
          <a href={availability.link} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 underline-offset-4 hover:text-foreground hover:underline">
            Voir les offres <ExternalLink className="size-3" aria-hidden />
          </a>
        )}
        <Link to="/plateformes" className="inline-flex items-center gap-1 underline-offset-4 hover:text-foreground hover:underline">
          <Settings2 className="size-3" aria-hidden /> Mes plateformes
        </Link>
        <span>Disponibilités fournies par JustWatch.</span>
      </div>
    </div>
  )
}

export function ProviderLogo({ provider, className }: { provider: WatchProvider; className?: string }) {
  const logo = posterUrl(provider.logoPath, 'w92')
  return (
    <span className={cn('grid size-8 shrink-0 place-items-center overflow-hidden rounded-md bg-muted text-xs font-semibold', className)}>
      {logo ? <img src={logo} alt="" loading="lazy" className="size-full object-cover" /> : provider.name.slice(0, 1)}
    </span>
  )
}

function ProviderChip({ provider, highlighted }: { provider: WatchProvider; highlighted: boolean }) {
  return (
    <li
      className={cn(
        'flex items-center gap-2 rounded-lg border bg-card py-1 pr-3 pl-1 text-sm',
        highlighted && 'border-primary/70 bg-primary/10',
      )}
    >
      <ProviderLogo provider={provider} />
      {provider.name}
    </li>
  )
}
