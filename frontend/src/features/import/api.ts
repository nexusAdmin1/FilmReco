import { api, unwrap } from '@/lib/api/client'

/** Appels HTTP de la feature « import ». Les types viennent du contrat OpenAPI généré. */
export const importApi = {
  /** Le ZIP est envoyé brut dans le corps de la requête. */
  upload: async (file: File) =>
    unwrap(
      await api.POST('/api/import', {
        body: file as unknown as string,
        bodySerializer: (body) => body as unknown as BodyInit,
        headers: { 'Content-Type': 'application/zip' },
      }),
    ),

  status: async () => unwrap(await api.GET('/api/import/status')),

  unmatched: async () => unwrap(await api.GET('/api/library/unmatched')),

  search: async (query: string, year?: number) =>
    unwrap(await api.GET('/api/films/search', { params: { query: { query, year } } })),

  match: async (entryId: string, tmdbId: number) => {
    const { error, response } = await api.PUT('/api/library/{entryId}/match', {
      params: { path: { entryId } },
      body: { tmdbId },
    })
    if (error || !response.ok) unwrap({ error: error ?? {}, response })
  },

  ignore: async (entryId: string) => {
    const { error, response } = await api.POST('/api/library/{entryId}/ignore', {
      params: { path: { entryId } },
    })
    if (error || !response.ok) unwrap({ error: error ?? {}, response })
  },
}
