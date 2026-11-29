import { X } from 'lucide-react'

import { Button } from '@/components/ui/button'
import { NativeSelect } from '@/components/ui/native-select'
import { countryName } from '@/lib/labels'

import { useGenres } from '../hooks/useSearch'
import type { SearchCriteria } from '../types'

const DECADES = [2020, 2010, 2000, 1990, 1980, 1970, 1960, 1950, 1940, 1930, 1920]
const COUNTRIES = ['FR', 'US', 'GB', 'JP', 'KR', 'IT', 'DE', 'ES', 'HK', 'CN', 'TW', 'IN', 'IR', 'SE', 'DK', 'BE', 'CA', 'MX', 'BR', 'AR']
const RUNTIMES = [
  { id: 'short', label: 'Moins de 1 h 30', min: undefined, max: 89 },
  { id: 'standard', label: '1 h 30 – 2 h', min: 90, max: 119 },
  { id: 'long', label: '2 h – 2 h 30', min: 120, max: 149 },
  { id: 'epic', label: 'Plus de 2 h 30', min: 150, max: undefined },
] as const

interface SearchFiltersProps {
  criteria: SearchCriteria
  onChange: (criteria: SearchCriteria) => void
}

/** Filtres de la recherche, sur une ligne au-dessus des résultats. */
export function SearchFilters({ criteria, onChange }: SearchFiltersProps) {
  const genres = useGenres()
  const runtime = RUNTIMES.find((r) => r.min === criteria.minRuntime && r.max === criteria.maxRuntime)?.id ?? ''
  const sortedCountries = [...COUNTRIES].sort((a, b) => countryName(a).localeCompare(countryName(b), 'fr'))
  const hasFilters = Object.values(criteria).some((v) => v !== undefined)

  const set = (patch: Partial<SearchCriteria>) => onChange({ ...criteria, ...patch })
  const num = (value: string) => (value ? Number(value) : undefined)

  return (
    <div className="grid grid-cols-2 gap-3 md:grid-cols-[repeat(4,minmax(0,1fr))_auto]">
      <NativeSelect
        aria-label="Genre"
        value={criteria.genreId ?? ''}
        onChange={(e) => set({ genreId: num(e.target.value) })}
      >
        <option value="">Genre : tous</option>
        {genres.data?.map((g) => (
          <option key={g.id} value={g.id}>
            {g.name}
          </option>
        ))}
      </NativeSelect>

      <NativeSelect aria-label="Décennie" value={criteria.decade ?? ''} onChange={(e) => set({ decade: num(e.target.value) })}>
        <option value="">Décennie : toutes</option>
        {DECADES.map((d) => (
          <option key={d} value={d}>
            Années {d}
          </option>
        ))}
      </NativeSelect>

      <NativeSelect aria-label="Pays" value={criteria.country ?? ''} onChange={(e) => set({ country: e.target.value || undefined })}>
        <option value="">Pays : tous</option>
        {sortedCountries.map((c) => (
          <option key={c} value={c}>
            {countryName(c)}
          </option>
        ))}
      </NativeSelect>

      <NativeSelect
        aria-label="Durée"
        value={runtime}
        onChange={(e) => {
          const r = RUNTIMES.find((x) => x.id === e.target.value)
          set({ minRuntime: r?.min, maxRuntime: r?.max })
        }}
      >
        <option value="">Durée : toutes</option>
        {RUNTIMES.map((r) => (
          <option key={r.id} value={r.id}>
            {r.label}
          </option>
        ))}
      </NativeSelect>

      <Button variant="ghost" onClick={() => onChange({})} disabled={!hasFilters} className="col-span-2 md:col-span-1">
        <X aria-hidden /> Effacer
      </Button>
    </div>
  )
}
