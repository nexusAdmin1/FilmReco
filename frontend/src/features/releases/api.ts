import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { api, unwrap } from '@/lib/api/client'
import type { components } from '@/lib/api/schema'
import { useOnlyMyPlatforms } from '@/lib/preferences'

export type ReleaseKind = 'cinema' | 'digital'
export type ReleaseFilm = components['schemas']['ReleaseFilm']

/** Sorties du mois. Le filtre « mes plateformes » n'a de sens qu'en numérique. */
export function useReleases(year: number, month: number, kind: ReleaseKind) {
  const [onlyMine] = useOnlyMyPlatforms()
  const onlyMyPlatforms = kind === 'digital' && onlyMine
  return useQuery({
    // Sous 'film' : une marque posée retire le film de la liste, comme ailleurs.
    queryKey: ['film', 'releases', year, month, kind, onlyMyPlatforms],
    queryFn: async () =>
      unwrap(await api.GET('/api/releases', { params: { query: { year, month, kind, onlyMyPlatforms } } })),
    staleTime: 30 * 60_000,
    placeholderData: keepPreviousData,
  })
}
