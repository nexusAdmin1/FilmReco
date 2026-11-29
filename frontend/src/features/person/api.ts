import { useQuery } from '@tanstack/react-query'

import { api, unwrap } from '@/lib/api/client'
import type { components } from '@/lib/api/schema'

export type Person = components['schemas']['PersonView']
export type PersonSeenFilm = components['schemas']['PersonSeenFilm']

export function usePerson(id: number | null) {
  return useQuery({
    queryKey: ['person', id],
    queryFn: async () => unwrap(await api.GET('/api/people/{id}', { params: { path: { id: id! } } })),
    enabled: id !== null,
    staleTime: 10 * 60_000,
  })
}
