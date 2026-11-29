import { Bookmark, Eye, EyeOff, type LucideIcon } from 'lucide-react'

import { Button } from '@/components/ui/button'
import type { MarkName } from '@/lib/api/films'
import { useMarkFilm } from '@/lib/queries/films'
import { cn } from '@/lib/utils'

const actions: { mark: MarkName; label: string; activeLabel: string; icon: LucideIcon }[] = [
  { mark: 'toWatch', label: 'À voir', activeLabel: 'Dans « À voir »', icon: Bookmark },
  { mark: 'seen', label: 'Déjà vu', activeLabel: 'Déjà vu', icon: Eye },
  { mark: 'notInterested', label: 'Pas pour moi', activeLabel: 'Écarté', icon: EyeOff },
]

interface MarkButtonsProps {
  film: { tmdbId: number; title: string }
  mark: string | null | undefined
  /** Icônes seules (cartes) ou boutons avec libellé (fiche). */
  compact?: boolean
  /** Masque « Déjà vu » (film déjà vu sur Letterboxd). */
  hideSeen?: boolean
}

/** « À voir », « Déjà vu », « Pas pour moi » : un clic pose la marque, un second la retire. */
export function MarkButtons({ film, mark, compact = false, hideSeen = false }: MarkButtonsProps) {
  const markFilm = useMarkFilm()

  return (
    <div className={cn('flex flex-wrap', compact ? 'gap-0.5' : 'gap-2')}>
      {actions
        .filter((a) => !(hideSeen && a.mark === 'seen'))
        .map(({ mark: action, label, activeLabel, icon: Icon }) => {
          const active = mark === action
          const text = active ? activeLabel : label
          return (
            <Button
              key={action}
              type="button"
              variant={active ? 'secondary' : compact ? 'ghost' : 'outline'}
              size={compact ? 'icon' : 'sm'}
              aria-pressed={active}
              aria-label={compact ? `${text} : ${film.title}` : undefined}
              title={compact ? (active ? `${activeLabel} (cliquer pour annuler)` : label) : undefined}
              disabled={markFilm.isPending}
              onClick={(e) => {
                e.stopPropagation()
                markFilm.mutate({ film, mark: active ? null : action, previous: mark ?? null })
              }}
              className={cn(compact && 'size-8 text-muted-foreground hover:text-foreground', active && 'text-primary')}
            >
              <Icon className={cn(active && action === 'toWatch' && 'fill-current')} aria-hidden />
              {!compact && text}
            </Button>
          )
        })}
    </div>
  )
}
