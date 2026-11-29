import { useQuery } from '@tanstack/react-query'

import { useOnlyMyPlatforms } from '@/lib/preferences'

import { suggestionsApi } from '../api'

// Toutes les clés commencent par 'suggestions' : une marque posée sur un film le retire aussitôt des trois onglets.

export function useSuggestions() {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: ['suggestions', onlyMine],
    queryFn: () => suggestionsApi.get(onlyMine),
    staleTime: 10 * 60_000,
  })
}

export function useHiddenGems() {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: ['suggestions', 'gems', onlyMine],
    queryFn: () => suggestionsApi.gems(onlyMine),
    staleTime: 10 * 60_000,
  })
}

export function useNewReleases() {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: ['suggestions', 'new', onlyMine],
    queryFn: () => suggestionsApi.newReleases(onlyMine),
    staleTime: 10 * 60_000,
  })
}
