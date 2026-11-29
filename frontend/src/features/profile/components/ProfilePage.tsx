import { Upload } from 'lucide-react'
import { Link } from 'react-router'

import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'

import { useProfile } from '../hooks/useProfile'
import { countryName, decadeLabel, filmCount, formatRating, runtimeLabels } from '../labels'
import type { Profile } from '../types'
import { AffinityList } from './AffinityList'
import { ColumnChart } from './ColumnChart'
import { Favorites } from './Favorites'
import { ProfileSection } from './ProfileSection'
import { StatsSection } from './StatsSection'

export function ProfilePage() {
  const { data, isPending, isError, error } = useProfile()

  if (isPending) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-24 w-2/3" />
        <div className="grid gap-6 md:grid-cols-3">
          <Skeleton className="h-64" />
          <Skeleton className="h-64" />
          <Skeleton className="h-64" />
        </div>
      </div>
    )
  }

  if (isError) {
    return <p className="text-destructive">{errorMessage(error)}</p>
  }

  return data.summary.filmCount === 0 ? <EmptyProfile /> : <FullProfile profile={data} />
}

function EmptyProfile() {
  return (
    <>
      <PageHeader
        eyebrow="Profil de goût"
        title="Votre cinéma, en chiffres."
        description="Importez votre export Letterboxd pour calculer votre profil : genres, réalisateurs et décennies, pondérés par vos notes."
      />
      <Button asChild size="lg">
        <Link to="/import">
          <Upload aria-hidden />
          Importer mon export Letterboxd
        </Link>
      </Button>
    </>
  )
}

function FullProfile({ profile }: { profile: Profile }) {
  const { summary } = profile

  return (
    <>
      <PageHeader
        eyebrow="Profil de goût"
        title="Votre cinéma, en chiffres."
        description="Les barres montrent ce que vous aimez plus (à droite) ou moins (à gauche) que votre note moyenne, en tenant compte du nombre de films vus."
      />

      <div className="grid gap-6 lg:grid-cols-[1fr_1.4fr]">
        <dl className="grid grid-cols-3 gap-4 self-start">
          <Stat label="Films vus" value={summary.filmCount.toString()} />
          <Stat label="Films notés" value={summary.ratedCount.toString()} />
          <Stat label="Note moyenne" value={`★ ${formatRating(summary.averageRating)}`} />
        </dl>
        <ProfileSection title="Vos notes" description="Répartition de vos notes Letterboxd.">
          <ColumnChart
            ariaLabel="Répartition des notes"
            height={110}
            columns={summary.ratingHistogram.map((b) => ({
              key: b.rating.toString(),
              label: Number.isInteger(b.rating) ? `${b.rating}★` : '',
              value: b.count,
              tooltip: `${formatRating(b.rating)} ★ : ${filmCount(b.count)}`,
            }))}
          />
        </ProfileSection>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-2">
        <ProfileSection title="Genres" description="Classés par affinité.">
          <AffinityList weights={profile.genres} />
        </ProfileSection>
        <ProfileSection title="Réalisateurs" description="Au moins deux films vus.">
          <AffinityList
            weights={profile.directors}
            emptyText="Aucun réalisateur avec au moins deux films vus pour l’instant."
          />
        </ProfileSection>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1.4fr_1fr]">
        <ProfileSection title="Décennies" description="Nombre de films vus par décennie.">
          <ColumnChart
            ariaLabel="Films vus par décennie"
            columns={profile.decades.map((d) => ({
              key: d.key,
              label: decadeLabel(d.key),
              value: d.filmCount,
              tooltip: `Années ${d.key} : ${filmCount(d.filmCount)}, ★ ${formatRating(d.averageRating)}`,
            }))}
          />
          <div className="mt-8">
            <AffinityList weights={[...profile.decades].sort((a, b) => b.affinity - a.affinity).slice(0, 5)} label={(k) => `Années ${k}`} />
          </div>
        </ProfileSection>
        <div className="space-y-6 self-start">
          <ProfileSection title="Pays" description="Au moins deux films vus." fill={false}>
            <AffinityList weights={profile.countries} label={countryName} />
          </ProfileSection>
          <ProfileSection title="Durée" fill={false}>
            <AffinityList weights={profile.runtimes} label={(k) => runtimeLabels[k] ?? k} />
          </ProfileSection>
        </div>
      </div>

      <StatsSection />

      {profile.favorites.length > 0 && (
        <section className="mt-12 space-y-6">
          <h2 className="font-display text-4xl">Vos coups de cœur</h2>
          <Favorites films={profile.favorites} />
        </section>
      )}
    </>
  )
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="min-w-0 rounded-xl border bg-card px-4 py-4">
      <dt className="text-xs tracking-wide text-muted-foreground uppercase">{label}</dt>
      <dd className="mt-1 font-display text-3xl whitespace-nowrap tabular-nums sm:text-4xl">{value}</dd>
    </div>
  )
}
