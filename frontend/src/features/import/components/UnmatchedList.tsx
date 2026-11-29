import { CircleCheck, EyeOff, Search, Star } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { useState } from 'react'

import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'

import { useIgnoreEntry, useMatchEntry, useUnmatchedEntries } from '../hooks/queries'
import type { UnmatchedEntry } from '../types'
import { CandidateSearch } from './CandidateSearch'

/** Écran « films non reconnus » : chaque film peut être associé à la main ou écarté. */
export function UnmatchedList() {
  const { data, isPending } = useUnmatchedEntries(true)
  const [openId, setOpenId] = useState<string | null>(null)

  if (isPending) {
    return <Skeleton className="h-24 w-full" />
  }

  if (!data || data.length === 0) {
    return (
      <Card>
        <CardContent className="flex items-center gap-3 text-muted-foreground">
          <CircleCheck className="size-5 text-emerald-400" aria-hidden />
          Tous vos films ont été reconnus.
        </CardContent>
      </Card>
    )
  }

  return (
    <section aria-labelledby="unmatched-title" className="space-y-4">
      <div>
        <h2 id="unmatched-title" className="font-display text-3xl">
          Films à vérifier
        </h2>
        <p className="text-sm text-muted-foreground">
          TMDB n’a pas trouvé ces films avec certitude. Associez-les au bon film, ou écartez-les.
        </p>
      </div>

      <ul className="divide-y rounded-xl border bg-card">
        <AnimatePresence initial={false}>
          {data.map((entry) => (
            <motion.li
              key={entry.id}
              layout
              exit={{ opacity: 0, height: 0 }}
              transition={{ duration: 0.2 }}
              className="overflow-hidden"
            >
              <UnmatchedItem
                entry={entry}
                open={openId === entry.id}
                onToggle={() => setOpenId((id) => (id === entry.id ? null : entry.id))}
              />
            </motion.li>
          ))}
        </AnimatePresence>
      </ul>
    </section>
  )
}

interface UnmatchedItemProps {
  entry: UnmatchedEntry
  open: boolean
  onToggle: () => void
}

function UnmatchedItem({ entry, open, onToggle }: UnmatchedItemProps) {
  const match = useMatchEntry()
  const ignore = useIgnoreEntry()
  const busy = match.isPending || ignore.isPending
  const error = match.error ?? ignore.error

  return (
    <div className="px-5 py-4">
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
        <div className="min-w-0 flex-1">
          {/* Titre affiché comme du texte : jamais interprété comme du HTML. */}
          <p className="truncate font-medium">{entry.title}</p>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
            <span>{entry.year ?? 'Année inconnue'}</span>
            {entry.rating != null && (
              <span className="flex items-center gap-1 text-primary">
                <Star className="size-3.5 fill-current" aria-hidden />
                {entry.rating}
              </span>
            )}
            {entry.inWatchlist && <Badge variant="outline">Watchlist</Badge>}
          </div>
        </div>
        <div className="flex gap-2">
          <Button size="sm" variant={open ? 'secondary' : 'outline'} onClick={onToggle} aria-expanded={open}>
            <Search aria-hidden /> Chercher
          </Button>
          <Button size="sm" variant="ghost" disabled={busy} onClick={() => ignore.mutate({ entryId: entry.id })}>
            <EyeOff aria-hidden /> Écarter
          </Button>
        </div>
      </div>

      {error && (
        <p role="alert" className="mt-2 text-sm text-destructive">
          {errorMessage(error)}
        </p>
      )}

      <AnimatePresence initial={false}>
        {open && (
          <motion.div
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: 'auto' }}
            exit={{ opacity: 0, height: 0 }}
            transition={{ duration: 0.25, ease: 'easeOut' }}
            className="overflow-hidden"
          >
            <div className="pt-4">
              <CandidateSearch
                initialQuery={entry.title}
                initialYear={entry.year}
                disabled={busy}
                onPick={(film) => match.mutate({ entryId: entry.id, tmdbId: film.tmdbId })}
              />
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  )
}
