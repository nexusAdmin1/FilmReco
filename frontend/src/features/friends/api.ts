import { api, unwrap } from '@/lib/api/client'
import type { components } from '@/lib/api/schema'

export type Friend = components['schemas']['FriendView']
export type Together = components['schemas']['TogetherView']

export const friendsApi = {
  list: async () => unwrap(await api.GET('/api/friends')),

  /** Le ZIP est envoyé brut dans le corps de la requête, comme pour mon propre import. */
  add: async ({ name, file }: { name: string; file: File }) =>
    unwrap(
      await api.POST('/api/friends', {
        params: { query: { name } },
        body: file as unknown as string,
        bodySerializer: (body) => body as unknown as BodyInit,
        headers: { 'Content-Type': 'application/zip' },
      }),
    ),

  remove: async (id: string) => {
    const { error, response } = await api.DELETE('/api/friends/{id}', { params: { path: { id } } })
    if (error || !response.ok) unwrap({ error: error ?? {}, response })
  },

  together: async (id: string, onlyMyPlatforms: boolean) =>
    unwrap(await api.GET('/api/friends/{id}/together', { params: { path: { id }, query: { onlyMyPlatforms } } })),
}
