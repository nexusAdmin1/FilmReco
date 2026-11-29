import { LoaderCircle, RefreshCw, Trash2, Upload, Users } from 'lucide-react'
import { Link, useSearchParams } from 'react-router'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Progress } from '@/components/ui/progress'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'
import { cn } from '@/lib/utils'

import type { Friend } from '../api'
import { useFriends, useRemoveFriend, useTogether } from '../hooks/queries'
import { AddFriendForm } from './AddFriendForm'

/** « Soirée à deux » : des films qu'aucun des deux n'a vus et qui devraient plaire aux deux. */
export function TogetherPage() {
  const [params, setParams] = useSearchParams()
  const { data: friends, isPending, isError, error } = useFriends()

  const selectedId = params.get('ami')
  const selected = friends?.find((f) => f.id === selectedId) ?? friends?.[0] ?? null

  function select(id: string) {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        next.set('ami', id)
        return next
      },
      { preventScrollReset: true },
    )
  }

  return (
    <>
      <PageHeader
        eyebrow="Soirée à deux"
        title="Un film pour deux."
        description="Ajoutez l’export Letterboxd d’un ami : FilmReco cherche les films qu’aucun de vous deux n’a vus et qui devraient vous plaire à tous les deux."
      />

      <div className="grid gap-8 lg:grid-cols-[17rem_1fr]">
        <aside className="space-y-4 lg:sticky lg:top-24 lg:self-start">
          {isPending ? (
            <Skeleton className="h-24" />
          ) : isError ? (
            <p className="text-sm text-destructive">{errorMessage(error)}</p>
          ) : (
            friends.length > 0 && (
              <ul className="space-y-2" aria-label="Vos amis">
                {friends.map((friend) => (
                  <FriendItem key={friend.id} friend={friend} active={friend.id === selected?.id} onSelect={() => select(friend.id)} />
                ))}
              </ul>
            )
          )}
          <AddFriendForm onAdded={select} />
        </aside>

        <div className="min-w-0">
          {selected ? (
            <TogetherResults friend={selected} />
          ) : (
            !isPending && (
              <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed px-6 py-16 text-center text-muted-foreground">
                <Users className="size-8 text-primary" aria-hidden />
                <p>Ajoutez un ami pour commencer.</p>
                <p className="max-w-md text-sm">
                  Il ou elle exporte ses données depuis letterboxd.com (Settings → Import &amp; Export → Export your data) et vous envoie le ZIP.
                </p>
              </div>
            )
          )}
        </div>
      </div>
    </>
  )
}

function FriendItem({ friend, active, onSelect }: { friend: Friend; active: boolean; onSelect: () => void }) {
  const remove = useRemoveFriend()
  const matching = friend.pending > 0

  return (
    <li
      className={cn(
        'group relative flex items-center gap-3 rounded-xl border bg-card px-3 py-2.5 transition-colors',
        active ? 'border-primary/60' : 'hover:border-primary/30',
      )}
    >
      <button type="button" onClick={onSelect} className="absolute inset-0 rounded-xl" aria-label={`Voir la soirée avec ${friend.name}`} aria-current={active} />
      <span className="grid size-9 shrink-0 place-items-center rounded-full bg-primary/15 font-display text-lg text-primary">
        {friend.name.slice(0, 1).toUpperCase()}
      </span>
      <span className="min-w-0 flex-1">
        <span className="block truncate text-sm font-medium">{friend.name}</span>
        <span className="block text-xs text-muted-foreground tabular-nums">
          {matching ? `Analyse… ${friend.matched}/${friend.filmCount}` : `${friend.matched} films reconnus`}
        </span>
        {matching && <Progress value={(100 * (friend.filmCount - friend.pending)) / Math.max(friend.filmCount, 1)} className="mt-1 h-1" />}
      </span>
      <Button
        variant="ghost"
        size="icon"
        className="relative z-10 size-8 text-muted-foreground opacity-60 group-hover:opacity-100 hover:text-destructive"
        aria-label={`Supprimer ${friend.name}`}
        disabled={remove.isPending}
        onClick={() => remove.mutate(friend.id)}
      >
        <Trash2 aria-hidden />
      </Button>
    </li>
  )
}

function TogetherResults({ friend }: { friend: Friend }) {
  const ready = friend.pending === 0
  const { data, isPending, isError, error, refetch, isFetching } = useTogether(friend.id, ready)

  if (!ready) {
    return (
      <div className="space-y-4">
        <p className="flex items-center gap-2 text-sm text-muted-foreground">
          <LoaderCircle className="size-4 animate-spin" aria-hidden />
          Analyse des films de {friend.name} ({friend.filmCount - friend.pending}/{friend.filmCount})…
        </p>
        <FilmGridSkeleton />
      </div>
    )
  }

  if (isPending) {
    return (
      <>
        <p className="mb-6 text-sm text-muted-foreground">On croise vos deux profils…</p>
        <FilmGridSkeleton />
      </>
    )
  }

  if (isError) {
    return (
      <div className="space-y-4">
        <p className="text-destructive">{errorMessage(error)}</p>
        <Button variant="outline" onClick={() => refetch()}>
          <RefreshCw aria-hidden /> Réessayer
        </Button>
      </div>
    )
  }

  if (data.profileIsEmpty) {
    return (
      <div className="space-y-4">
        <p className="text-muted-foreground">Importez d’abord votre propre historique Letterboxd.</p>
        <Button asChild>
          <Link to="/import">
            <Upload aria-hidden /> Importer
          </Link>
        </Button>
      </div>
    )
  }

  const scores = new Map(data.films.map((f) => [f.film.tmdbId, f]))
  // La carte affiche le score commun ; la ligne du dessous détaille celui de chacun.
  const films = data.films.map((f) => ({ ...f.film, score: f.score }))

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <p className="text-sm text-muted-foreground">
          {films.length === 0
            ? `Aucun film en commun pour l’instant avec ${data.friendName}.`
            : `${films.length} films pour vous et ${data.friendName} · le score commun favorise les films qui plaisent autant aux deux.`}
        </p>
        <div className="flex items-center gap-2">
          <PlatformsToggle />
          <Button variant="ghost" size="sm" onClick={() => refetch()} disabled={isFetching}>
            <RefreshCw className={isFetching ? 'animate-spin' : undefined} aria-hidden /> Actualiser
          </Button>
        </div>
      </div>
      <FilmGrid
        films={films}
        extra={(film) => {
          const s = scores.get(film.tmdbId)
          if (!s) return null
          return (
            <p className="mt-1 flex gap-3 text-xs text-muted-foreground tabular-nums">
              <span>
                Vous <strong className="font-semibold text-foreground">{Math.round(s.myScore)}</strong>
              </span>
              <span>
                {data.friendName} <strong className="font-semibold text-foreground">{Math.round(s.friendScore)}</strong>
              </span>
            </p>
          )
        }}
      />
    </div>
  )
}
