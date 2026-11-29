import { X } from 'lucide-react'
import { Dialog } from 'radix-ui'

import { useFilmSheet } from '@/components/film/useFilmSheet'

import { FilmDetailsContent } from './FilmDetailsContent'

/** Panneau latéral de la fiche film, ouvert depuis n'importe quelle carte (?film=… dans l'URL). */
export function FilmSheet() {
  const { filmId, close } = useFilmSheet()

  return (
    <Dialog.Root open={filmId !== null} onOpenChange={(open) => !open && close()}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0" />
        <Dialog.Content
          aria-describedby={undefined}
          className="fixed inset-y-0 right-0 z-50 flex w-full max-w-2xl flex-col border-l bg-background shadow-2xl outline-none data-[state=closed]:animate-out data-[state=closed]:duration-200 data-[state=closed]:slide-out-to-right data-[state=open]:animate-in data-[state=open]:duration-300 data-[state=open]:slide-in-from-right"
        >
          {/* Barre fixe : le bouton de fermeture reste accessible sans recouvrir le contenu. */}
          <div className="flex h-12 flex-none items-center justify-end border-b border-border/60 px-3">
            <Dialog.Close className="rounded-full p-2 text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none">
              <X className="size-5" aria-hidden />
              <span className="sr-only">Fermer la fiche</span>
            </Dialog.Close>
          </div>
          <div className="flex-1 overflow-y-auto overscroll-contain">
            {/* La clé remet le défilement en haut quand on passe d'un film à un autre. */}
            {filmId !== null && <FilmDetailsContent key={filmId} filmId={filmId} />}
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
