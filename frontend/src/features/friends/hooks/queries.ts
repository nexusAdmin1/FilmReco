import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { useOnlyMyPlatforms } from '@/lib/preferences'

import { friendsApi } from '../api'

export const friendKeys = {
  list: ['friends', 'list'] as const,
  together: (id: string, onlyMine: boolean) => ['friends', id, 'together', onlyMine] as const,
}

/** Tant qu'un export d'ami est en cours de rapprochement avec TMDB, la liste se rafraîchit toute seule. */
export function useFriends() {
  return useQuery({
    queryKey: friendKeys.list,
    queryFn: friendsApi.list,
    refetchInterval: (query) => (query.state.data?.some((f) => f.pending > 0) ? 1500 : false),
  })
}

export function useTogether(id: string | null, ready: boolean) {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: friendKeys.together(id ?? '', onlyMine),
    queryFn: () => friendsApi.together(id!, onlyMine),
    enabled: id !== null && ready,
    staleTime: 10 * 60_000,
  })
}

export function useAddFriend() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: friendsApi.add,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: friendKeys.list }),
  })
}

export function useRemoveFriend() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: friendsApi.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['friends'] }),
  })
}
