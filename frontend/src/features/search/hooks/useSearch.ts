import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'

import { useOnlyMyPlatforms } from '@/lib/preferences'

import { searchApi } from '../api'
import type { SearchCriteria } from '../types'

const toNumber = (value: string | null) => (value && /^\d+$/.test(value) ? Number(value) : undefined)

/** Les critères vivent dans l'URL (?genre=…&decade=…) : on peut partager ou recharger une recherche. */
export function useSearchCriteria() {
  const [params, setParams] = useSearchParams()

  const criteria: SearchCriteria = {
    genreId: toNumber(params.get('genre')),
    decade: toNumber(params.get('decade')),
    country: params.get('country') ?? undefined,
    minRuntime: toNumber(params.get('min')),
    maxRuntime: toNumber(params.get('max')),
  }

  function update(next: SearchCriteria) {
    const entries: [string, string | number | undefined][] = [
      ['genre', next.genreId],
      ['decade', next.decade],
      ['country', next.country],
      ['min', next.minRuntime],
      ['max', next.maxRuntime],
    ]
    setParams(
      Object.fromEntries(entries.filter(([, v]) => v !== undefined && v !== '').map(([k, v]) => [k, String(v)])),
      { replace: true },
    )
  }

  return [criteria, update] as const
}

export function useGenres() {
  return useQuery({ queryKey: ['genres'], queryFn: searchApi.genres, staleTime: Infinity })
}

export function useSearchResults(criteria: SearchCriteria) {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: ['search', criteria, onlyMine],
    queryFn: () => searchApi.search(criteria, onlyMine),
    placeholderData: keepPreviousData,
    staleTime: 10 * 60_000,
  })
}
