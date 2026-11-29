import { api, unwrap } from '@/lib/api/client'

import type { SearchCriteria } from './types'

export const searchApi = {
  genres: async () => unwrap(await api.GET('/api/films/genres')),
  search: async (criteria: SearchCriteria, onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/search', { params: { query: { ...criteria, onlyMyPlatforms } } })),
}
