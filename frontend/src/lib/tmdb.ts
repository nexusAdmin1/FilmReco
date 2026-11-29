/** Tailles d'images proposées par TMDB (https://developer.themoviedb.org/docs/image-basics). */
export type PosterSize = 'w92' | 'w154' | 'w185' | 'w342' | 'w500' | 'w780'

export function posterUrl(path: string | null | undefined, size: PosterSize = 'w185'): string | null {
  return path ? `https://image.tmdb.org/t/p/${size}${path}` : null
}
