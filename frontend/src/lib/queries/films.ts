import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'

import { toast } from '@/components/ui/toast'
import { filmsApi, type MarkName, type RankedFilm } from '@/lib/api/films'
import { errorMessage } from '@/lib/api/client'
import { useOnlyMyPlatforms } from '@/lib/preferences'

export const filmKeys = {
  details: (id: number) => ['film', id] as const,
  similar: (id: number, onlyMine: boolean) => ['film', id, 'similar', onlyMine] as const,
  watchlist: (onlyMine: boolean) => ['watchlist', onlyMine] as const,
  platforms: ['platforms'] as const,
}

export function useFilmDetails(id: number | null) {
  return useQuery({
    queryKey: filmKeys.details(id ?? 0),
    queryFn: () => filmsApi.details(id!),
    enabled: id !== null,
    staleTime: 10 * 60_000,
  })
}

export function useSimilarFilms(id: number | null) {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: filmKeys.similar(id ?? 0, onlyMine),
    queryFn: () => filmsApi.similar(id!, onlyMine),
    enabled: id !== null,
    staleTime: 10 * 60_000,
  })
}

export function useWatchlist() {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({ queryKey: filmKeys.watchlist(onlyMine), queryFn: () => filmsApi.watchlist(onlyMine) })
}

export function usePlatforms() {
  return useQuery({ queryKey: filmKeys.platforms, queryFn: filmsApi.platforms, staleTime: Infinity })
}

export function useSetPlatforms() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: filmsApi.setPlatforms,
    onSuccess: (view) => {
      queryClient.setQueryData(filmKeys.platforms, view)
      void refreshLists(queryClient)
    },
  })
}

/** Listes qui dépendent des marques et des plateformes (pas les données de référence). */
const LIST_KEYS = [['suggestions'], ['search'], ['quiz', 'results'], ['watchlist'], ['film'], ['profile'], ['person'], ['friends']] as const

function refreshLists(queryClient: QueryClient) {
  return Promise.all(LIST_KEYS.map((queryKey) => queryClient.invalidateQueries({ queryKey })))
}

/** Une liste de films en cache : un tableau, ou un objet { films } (suggestions, questionnaire). */
type CachedList = RankedFilm[] | { films: RankedFilm[] } | undefined

function updateList(queryClient: QueryClient, queryKey: readonly unknown[], update: (films: RankedFilm[]) => RankedFilm[]) {
  queryClient.setQueriesData<CachedList>({ queryKey }, (old) => {
    if (Array.isArray(old)) return update(old)
    if (old && typeof old === 'object' && 'films' in old && Array.isArray(old.films)) return { ...old, films: update(old.films) }
    return old
  })
}

/** Reflète une marque dans les listes en cache, avant même la réponse du serveur. */
function applyMark(queryClient: QueryClient, tmdbId: number, mark: MarkName | null) {
  const setMark = (films: RankedFilm[]) =>
    films.map((f) => (f.tmdbId === tmdbId ? { ...f, mark, inWatchlist: mark === 'toWatch' || (f.inWatchlist && mark === null) } : f))
  const without = (films: RankedFilm[]) => films.filter((f) => f.tmdbId !== tmdbId)
  const hides = mark === 'notInterested' || mark === 'seen'

  // Suggestions et questionnaire écartent aussi les films « À voir ».
  for (const key of [['suggestions'], ['quiz', 'results']]) updateList(queryClient, key, mark ? without : setMark)
  // Recherche, watchlist, « plus comme celui-ci » : on garde les films à voir, on retire les autres.
  for (const key of [['search'], ['watchlist'], ['film']]) updateList(queryClient, key, hides ? without : setMark)
}

const markMessages: Record<MarkName, string> = {
  toWatch: 'ajouté à « À voir »',
  notInterested: 'ne vous sera plus proposé',
  seen: 'marqué comme déjà vu',
}

export interface MarkVariables {
  film: { tmdbId: number; title: string }
  /** null = retirer la marque. */
  mark: MarkName | null
  rating?: number
  /** Marque d'avant, pour « Annuler ». */
  previous?: string | null
  silent?: boolean
}

/**
 * Poser ou retirer une marque. Mise à jour optimiste : le film quitte tout de suite les listes
 * où il n'a plus sa place (suggestions…), puis tout est rechargé depuis le serveur.
 */
export function useMarkFilm() {
  const queryClient = useQueryClient()

  const mutation = useMutation({
    mutationFn: ({ film, mark, rating }: MarkVariables) =>
      mark === null ? filmsApi.unmark(film.tmdbId) : filmsApi.mark(film.tmdbId, mark, rating),
    onMutate: async ({ film, mark }) => {
      await queryClient.cancelQueries({ queryKey: ['suggestions'] })
      applyMark(queryClient, film.tmdbId, mark)
    },
    onSuccess: (_data, variables) => {
      if (variables.silent) return
      const undo = () =>
        mutation.mutate({
          film: variables.film,
          mark: (variables.previous as MarkName | null | undefined) ?? null,
          silent: true,
        })
      toast(
        variables.mark ? `${variables.film.title} ${markMessages[variables.mark]}` : `${variables.film.title} : marque retirée`,
        { label: 'Annuler', onClick: undo },
      )
    },
    onError: (error) => toast(errorMessage(error)),
    onSettled: () => refreshLists(queryClient),
  })

  return mutation
}
