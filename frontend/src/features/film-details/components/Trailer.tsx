import { Play } from 'lucide-react'
import { useState } from 'react'

/**
 * Bande-annonce YouTube. Rien n'est chargé depuis YouTube tant qu'on n'a pas cliqué
 * (vignette seule), puis lecteur youtube-nocookie.
 */
export function Trailer({ youtubeKey, title }: { youtubeKey: string; title: string }) {
  const [playing, setPlaying] = useState(false)
  const key = encodeURIComponent(youtubeKey)

  return (
    <div className="relative aspect-video overflow-hidden rounded-xl border bg-card">
      {playing ? (
        <iframe
          src={`https://www.youtube-nocookie.com/embed/${key}?autoplay=1&rel=0`}
          title={`Bande-annonce de ${title}`}
          allow="autoplay; encrypted-media; picture-in-picture; fullscreen"
          referrerPolicy="strict-origin-when-cross-origin"
          className="size-full"
        />
      ) : (
        <button
          type="button"
          onClick={() => setPlaying(true)}
          className="group relative flex size-full items-center justify-center focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          aria-label={`Lire la bande-annonce de ${title}`}
        >
          <img
            src={`https://i.ytimg.com/vi/${key}/hqdefault.jpg`}
            alt=""
            loading="lazy"
            onError={(e) => (e.currentTarget.hidden = true)}
            className="absolute inset-0 size-full object-cover opacity-60 transition-opacity group-hover:opacity-80"
          />
          <span className="relative grid size-16 place-items-center rounded-full bg-primary text-primary-foreground shadow-lg transition-transform group-hover:scale-110">
            <Play className="size-7 translate-x-0.5 fill-current" aria-hidden />
          </span>
        </button>
      )}
    </div>
  )
}
