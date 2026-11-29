import { motion } from 'motion/react'

import { FilmPoster } from '@/components/film/FilmPoster'
import { useFilmSheet } from '@/components/film/useFilmSheet'
import { Skeleton } from '@/components/ui/skeleton'
import { formatRuntime } from '@/lib/labels'

import { useStats } from '../hooks/useProfile'
import { filmCount, formatRating } from '../labels'
import type { StatFilm, Stats } from '../types'
import { ColumnChart } from './ColumnChart'
import { ProfileSection } from './ProfileSection'

/** Bilan façon « Letterboxd Year in Review » : heures, films par année, réalisateurs les plus vus, records. */
export function StatsSection() {
  const { data, isPending, isError } = useStats()

  if (isError) return null
  if (isPending) {
    return (
      <div className="mt-12 space-y-6">
        <Skeleton className="h-10 w-64" />
        <Skeleton className="h-56" />
      </div>
    )
  }

  return <StatsContent stats={data} />
}

function StatsContent({ stats }: { stats: Stats }) {
  const hours = Math.round(stats.totalMinutes / 60)
  const days = (stats.totalMinutes / 60 / 24).toLocaleString('fr-FR', { maximumFractionDigits: 1 })

  return (
    <section className="mt-12 space-y-6">
      <h2 className="font-display text-4xl">Vos statistiques</h2>

      <dl className="grid grid-cols-2 gap-4 sm:grid-cols-4">
        <Tile label="Heures de cinéma" value={hours.toLocaleString('fr-FR')} hint={`soit ${days} jours`} />
        <Tile label="Réalisateurs" value={stats.directorCount.toString()} hint="différents" />
        <Tile label="Pays" value={stats.countryCount.toString()} hint="de production" />
        <Tile
          label="Durée moyenne"
          value={formatRuntime(stats.filmCount ? Math.round(stats.totalMinutes / stats.filmCount) : null) ?? '—'}
          hint="par film"
        />
      </dl>

      <div className="grid gap-6 lg:grid-cols-[1.4fr_1fr]">
        <ProfileSection
          title="Films vus par année"
          description={
            stats.undatedCount > 0
              ? `D’après vos dates de visionnage Letterboxd. ${filmCount(stats.undatedCount)} sans date ne sont pas comptés.`
              : 'D’après vos dates de visionnage Letterboxd.'
          }
        >
          {stats.years.length === 0 ? (
            <p className="text-sm text-muted-foreground">Aucune date de visionnage dans votre export. Réimportez-le pour remplir ce graphique.</p>
          ) : (
            <ColumnChart
              ariaLabel="Films vus par année"
              columns={stats.years.map((y) => ({
                key: y.year.toString(),
                label: stats.years.length > 12 ? `’${y.year.toString().slice(2)}` : y.year.toString(),
                value: y.count,
                tooltip: `${y.year} : ${filmCount(y.count)}, ${Math.round(y.minutes / 60)} h${y.averageRating != null ? `, ★ ${formatRating(y.averageRating)}` : ''}`,
              }))}
            />
          )}
        </ProfileSection>

        <ProfileSection title="Les plus vus" description="Réalisateurs dont vous avez vu au moins deux films.">
          {stats.topDirectors.length === 0 ? (
            <p className="text-sm text-muted-foreground">Pas encore de réalisateur fétiche.</p>
          ) : (
            <ol className="space-y-2.5">
              {stats.topDirectors.map((d, i) => (
                <li key={d.name} className="flex items-baseline gap-3 text-sm">
                  <span className="w-5 text-right text-xs text-muted-foreground tabular-nums">{i + 1}</span>
                  <span className="min-w-0 flex-1 truncate">{d.name}</span>
                  <span className="text-muted-foreground tabular-nums">{filmCount(d.count)}</span>
                  <span className="w-12 text-right text-muted-foreground tabular-nums">
                    {d.averageRating != null ? `★ ${formatRating(d.averageRating)}` : ''}
                  </span>
                </li>
              ))}
            </ol>
          )}
        </ProfileSection>
      </div>

      <ul className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        <RecordCard label="Le plus long" film={stats.longest} detail={(f) => formatRuntime(f.runtimeMinutes)} />
        <RecordCard label="Le plus court" film={stats.shortest} detail={(f) => formatRuntime(f.runtimeMinutes)} />
        <RecordCard label="Le plus ancien" film={stats.oldest} detail={(f) => f.year?.toString()} />
        <RecordCard label="Le plus récent" film={stats.newest} detail={(f) => f.year?.toString()} />
      </ul>
    </section>
  )
}

function Tile({ label, value, hint }: { label: string; value: string; hint: string }) {
  return (
    <div className="min-w-0 rounded-xl border bg-card px-4 py-4">
      <dt className="text-xs tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 font-display text-3xl whitespace-nowrap tabular-nums sm:text-4xl">{value}</dd>
      <dd className="text-xs text-muted-foreground">{hint}</dd>
    </div>
  )
}

function RecordCard({ label, film, detail }: { label: string; film: StatFilm | null; detail: (f: StatFilm) => string | null | undefined }) {
  const { open } = useFilmSheet()
  if (!film) return null
  return (
    <motion.li initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }}>
      <button
        type="button"
        onClick={() => open(film.tmdbId)}
        className="flex w-full items-center gap-3 rounded-xl border bg-card p-3 text-left transition-colors hover:border-primary/50"
      >
        <FilmPoster path={film.posterPath} title={film.title} size="w92" className="w-12 shrink-0" />
        <span className="min-w-0">
          <span className="block text-xs tracking-wide text-muted-foreground uppercase">{label}</span>
          <span className="block truncate text-sm font-medium">{film.title}</span>
          <span className="block text-xs text-muted-foreground tabular-nums">{detail(film)}</span>
        </span>
      </button>
    </motion.li>
  )
}
