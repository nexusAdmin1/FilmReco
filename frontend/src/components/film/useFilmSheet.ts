import { useSearchParams } from 'react-router'

/** La fiche ouverte vit dans l'URL (?film=949) : lien partageable, et « retour » la referme. */
export function useFilmSheet() {
  const [params, setParams] = useSearchParams()
  const raw = params.get('film')
  const filmId = raw && /^\d{1,9}$/.test(raw) ? Number(raw) : null

  function open(tmdbId: number) {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        next.set('film', String(tmdbId))
        return next
      },
      { preventScrollReset: true },
    )
  }

  function close() {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        next.delete('film')
        return next
      },
      { preventScrollReset: true },
    )
  }

  return { filmId, open, close }
}
