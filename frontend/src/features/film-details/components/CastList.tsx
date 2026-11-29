import { Link } from 'react-router'

import type { components } from '@/lib/api/schema'
import { posterUrl } from '@/lib/tmdb'

type CastMember = components['schemas']['CastMember']

const initials = (name: string) =>
  name
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part[0])
    .join('')

export function CastList({ cast }: { cast: CastMember[] }) {
  return (
    <ul className="-mx-6 flex gap-4 overflow-x-auto px-6 pb-2">
      {cast.map((person) => {
        const photo = posterUrl(person.profilePath, 'w185')
        return (
          <li key={`${person.id}-${person.character}`} className="w-20 shrink-0 text-center">
            <Link to={`/personne/${person.id}`} className="group block rounded-md focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:outline-none">
              <div className="mx-auto mb-2 grid size-16 place-items-center overflow-hidden rounded-full bg-muted text-sm font-medium text-muted-foreground ring-1 ring-border transition-shadow group-hover:ring-2 group-hover:ring-primary">
                {photo ? <img src={photo} alt="" loading="lazy" className="size-full object-cover" /> : initials(person.name)}
              </div>
              <p className="text-xs leading-tight font-medium group-hover:text-primary">{person.name}</p>
              {person.character && <p className="mt-0.5 text-xs leading-tight text-muted-foreground">{person.character}</p>}
            </Link>
          </li>
        )
      })}
    </ul>
  )
}
