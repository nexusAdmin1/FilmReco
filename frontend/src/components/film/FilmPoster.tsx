import { Film } from 'lucide-react'

import { cn } from '@/lib/utils'
import { posterUrl, type PosterSize } from '@/lib/tmdb'

interface FilmPosterProps {
  path: string | null | undefined
  title: string
  size?: PosterSize
  className?: string
}

/** Affiche de film au ratio 2:3, avec un repli élégant quand TMDB n'a pas d'image. */
export function FilmPoster({ path, title, size = 'w185', className }: FilmPosterProps) {
  const url = posterUrl(path, size)

  return (
    <div className={cn('relative aspect-[2/3] overflow-hidden rounded-md bg-muted ring-1 ring-border', className)}>
      {url ? (
        <img src={url} alt={`Affiche de ${title}`} loading="lazy" className="size-full object-cover" />
      ) : (
        <div className="flex size-full items-center justify-center text-muted-foreground">
          <Film className="size-1/3" aria-hidden />
        </div>
      )}
    </div>
  )
}
