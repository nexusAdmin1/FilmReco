/** Libellés partagés entre les features (pays, durées, notes…). */

const regions = new Intl.DisplayNames(['fr'], { type: 'region' })

export function countryName(code: string): string {
  try {
    return regions.of(code) ?? code
  } catch {
    return code
  }
}

export const runtimeLabels: Record<string, string> = {
  lt90: 'Moins de 1 h 30',
  '90-119': '1 h 30 – 2 h',
  '120-149': '2 h – 2 h 30',
  '150+': 'Plus de 2 h 30',
}

export function formatRuntime(minutes: number | null | undefined): string | null {
  if (!minutes) return null
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  return h === 0 ? `${m} min` : `${h} h ${m.toString().padStart(2, '0')}`
}

export const formatRating = (value: number | null | undefined) =>
  value == null ? '—' : value.toLocaleString('fr-FR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })

export const filmCount = (n: number) => `${n} film${n > 1 ? 's' : ''}`

/** Libellé d'une raison d'affinité renvoyée par l'API (dimension + valeur). */
export function reasonLabel(dimension: string, key: string): string {
  switch (dimension) {
    case 'decade':
      return `Années ${key}`
    case 'country':
      return countryName(key)
    case 'runtime':
      return runtimeLabels[key] ?? key
    default:
      return key
  }
}
