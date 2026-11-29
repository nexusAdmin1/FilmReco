import { api, unwrap } from '@/lib/api/client'

export const profileApi = {
  get: async () => unwrap(await api.GET('/api/profile')),
  stats: async () => unwrap(await api.GET('/api/stats')),
}
