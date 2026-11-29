import { Star } from 'lucide-react'
import { useState } from 'react'

import { cn } from '@/lib/utils'

interface StarRatingProps {
  value: number | null
  onChange: (value: number) => void
  disabled?: boolean
}

/** Note de 0,5 à 5 par demi-étoile, comme sur Letterboxd. Chaque étoile a deux zones cliquables. */
export function StarRating({ value, onChange, disabled }: StarRatingProps) {
  const [hover, setHover] = useState<number | null>(null)
  const shown = hover ?? value ?? 0

  return (
    <div className="flex items-center gap-0.5" role="radiogroup" aria-label="Votre note" onMouseLeave={() => setHover(null)}>
      {[1, 2, 3, 4, 5].map((star) => {
        const fill = shown >= star ? 'full' : shown >= star - 0.5 ? 'half' : 'empty'
        return (
          <span key={star} className="relative size-6">
            <Star className="absolute inset-0 size-6 text-muted-foreground/50" aria-hidden />
            {fill !== 'empty' && (
              <span className={cn('absolute inset-y-0 left-0 overflow-hidden', fill === 'half' ? 'w-1/2' : 'w-full')}>
                <Star className="size-6 fill-primary text-primary" aria-hidden />
              </span>
            )}
            {[star - 0.5, star].map((v, i) => (
              <button
                key={v}
                type="button"
                role="radio"
                aria-checked={value === v}
                aria-label={`${String(v).replace('.', ',')} étoile${v > 1 ? 's' : ''}`}
                disabled={disabled}
                onMouseEnter={() => setHover(v)}
                onFocus={() => setHover(v)}
                onBlur={() => setHover(null)}
                onClick={() => onChange(v)}
                className={cn(
                  'absolute inset-y-0 w-1/2 cursor-pointer rounded-sm focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
                  i === 0 ? 'left-0' : 'right-0',
                )}
              />
            ))}
          </span>
        )
      })}
    </div>
  )
}
