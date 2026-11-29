import { api, unwrap } from './client'
import type { components } from './schema'

export type RankedFilm = components['schemas']['RankedFilm']
export type FilmDetails = components['schemas']['FilmDetailsView']
export type WatchProvider = components['schemas']['WatchProvider']
export type MarkName = 'toWatch' | 'notInterested' | 'seen'

/** Appels HTTP partagés entre les pages : fiche film, marques, watchlist, plateformes. */
export const filmsApi = {
  details: async (tmdbId: number) => unwrap(await api.GET('/api/films/{tmdbId}', { params: { path: { tmdbId } } })),

  similar: async (tmdbId: number, onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/films/{tmdbId}/similar', { params: { path: { tmdbId }, query: { onlyMyPlatforms } } })),

  mark: async (tmdbId: number, mark: MarkName, rating?: number) => {
    const { error, response } = await api.PUT('/api/films/{tmdbId}/mark', {
      params: { path: { tmdbId } },
      body: { mark, rating: rating ?? null },
    })
    if (error || !response.ok) unwrap({ error: error ?? {}, response })
  },

  unmark: async (tmdbId: number) => {
    const { error, response } = await api.DELETE('/api/films/{tmdbId}/mark', { params: { path: { tmdbId } } })
    if (error || !response.ok) unwrap({ error: error ?? {}, response })
  },

  watchlist: async (onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/watchlist', { params: { query: { onlyMyPlatforms } } })),

  platforms: async () => unwrap(await api.GET('/api/settings/platforms')),

  setPlatforms: async (providerIds: number[]) =>
    unwrap(await api.PUT('/api/settings/platforms', { body: { providerIds } })),
}
