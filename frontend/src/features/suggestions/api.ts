import { api, unwrap } from '@/lib/api/client'

export const suggestionsApi = {
  get: async (onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/suggestions', { params: { query: { onlyMyPlatforms } } })),

  gems: async (onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/suggestions/gems', { params: { query: { onlyMyPlatforms } } })),

  newReleases: async (onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/suggestions/new', { params: { query: { onlyMyPlatforms } } })),
}
