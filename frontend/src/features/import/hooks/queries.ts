import { keepPreviousData, useMutation, useMutationState, useQuery, useQueryClient } from '@tanstack/react-query'

import { importApi } from '../api'

export const importKeys = {
  status: ['import', 'status'] as const,
  unmatched: ['import', 'unmatched'] as const,
  search: (query: string, year?: number) => ['import', 'search', query, year] as const,
}

/** Progression de l'import : interroge le serveur toutes les 1,5 s tant que des films sont en cours de rapprochement. */
export function useImportStatus() {
  return useQuery({
    queryKey: importKeys.status,
    queryFn: importApi.status,
    refetchInterval: (query) => ((query.state.data?.pending ?? 0) > 0 ? 1500 : false),
  })
}

export function useUnmatchedEntries(enabled: boolean) {
  return useQuery({ queryKey: importKeys.unmatched, queryFn: importApi.unmatched, enabled })
}

const uploadKey = ['import', 'upload'] as const

export function useUploadExport() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationKey: uploadKey,
    mutationFn: importApi.upload,
    onSuccess: () => queryClient.invalidateQueries(),
  })
}

/** Bilan du dernier import réussi (survit au démontage de la zone de dépôt pendant le rapprochement). */
export function useLastImportSummary() {
  const summaries = useMutationState({
    filters: { mutationKey: uploadKey, status: 'success' },
    select: (mutation) => mutation.state.data as Awaited<ReturnType<typeof importApi.upload>> | undefined,
  })
  return summaries.at(-1)
}

export function useFilmSearch(query: string, year: number | undefined) {
  const trimmed = query.trim()
  return useQuery({
    queryKey: importKeys.search(trimmed, year),
    queryFn: () => importApi.search(trimmed, year),
    enabled: trimmed.length >= 2,
    placeholderData: keepPreviousData,
    staleTime: 5 * 60_000,
  })
}

/** Correction manuelle ou mise à l'écart : on retire tout de suite le film de la liste (mise à jour optimiste). */
function useResolveEntry<TVariables extends { entryId: string }>(fn: (vars: TVariables) => Promise<void>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onMutate: async ({ entryId }) => {
      await queryClient.cancelQueries({ queryKey: importKeys.unmatched })
      const previous = queryClient.getQueryData(importKeys.unmatched)
      queryClient.setQueryData(importKeys.unmatched, (old: { id: string }[] | undefined) =>
        old?.filter((e) => e.id !== entryId),
      )
      return { previous }
    },
    onError: (_error, _vars, context) => queryClient.setQueryData(importKeys.unmatched, context?.previous),
    onSettled: () => queryClient.invalidateQueries(),
  })
}

export const useMatchEntry = () =>
  useResolveEntry(({ entryId, tmdbId }: { entryId: string; tmdbId: number }) => importApi.match(entryId, tmdbId))

export const useIgnoreEntry = () => useResolveEntry(({ entryId }: { entryId: string }) => importApi.ignore(entryId))
