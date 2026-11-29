import createClient from 'openapi-fetch'
import type { paths } from './schema'

/**
 * Client HTTP typé, généré depuis l'OpenAPI du backend (`npm run api:generate`).
 * Les URLs sont relatives : en dev, Vite relaie /api vers le backend.
 */
export const api = createClient<paths>({ baseUrl: '/' })

/** Erreur au format ProblemDetails (RFC 9457) renvoyée par l'API. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly problem: ProblemDetails

  constructor(problem: ProblemDetails) {
    super(problem.title ?? 'Erreur inattendue')
    this.name = 'ApiError'
    this.problem = problem
  }
}

/** Déballe une réponse openapi-fetch : renvoie les données ou lève une ApiError. */
export function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (result.error !== undefined || result.data === undefined) {
    const problem = (result.error ?? {}) as ProblemDetails
    throw new ApiError({ status: result.response.status, ...problem })
  }
  return result.data
}

/** Message lisible pour l'utilisateur à partir de n'importe quelle erreur d'appel API. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return error.problem.detail ?? error.problem.title ?? 'Erreur inattendue'
  }
  return 'Impossible de joindre le serveur.'
}
