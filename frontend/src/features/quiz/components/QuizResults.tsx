import { Pencil, RefreshCw, RotateCcw } from 'lucide-react'

import { FilmGrid, FilmGridSkeleton } from '@/components/film/FilmGrid'
import { PlatformsToggle } from '@/components/film/PlatformsToggle'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { errorMessage } from '@/lib/api/client'

import { useQuizResults } from '../hooks/useQuiz'
import type { QuizAnswers, QuizQuestion } from '../types'

interface QuizResultsProps {
  questions: QuizQuestion[]
  answers: QuizAnswers
  onEdit: () => void
  onRestart: () => void
}

export function QuizResults({ questions, answers, onEdit, onRestart }: QuizResultsProps) {
  const { data, isPending, isError, error, refetch } = useQuizResults(answers, true)

  const chosen = questions.map((q) => q.options.find((o) => o.id === answers[q.id])?.label).filter(Boolean)

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <ul className="flex flex-wrap gap-2" aria-label="Vos réponses">
          {chosen.map((label) => (
            <li key={label}>
              <Badge variant="secondary">{label}</Badge>
            </li>
          ))}
        </ul>
        <div className="flex flex-wrap items-center gap-2">
          <PlatformsToggle />
          <Button variant="ghost" size="sm" onClick={onEdit}>
            <Pencil aria-hidden /> Modifier
          </Button>
          <Button variant="outline" size="sm" onClick={onRestart}>
            <RotateCcw aria-hidden /> Recommencer
          </Button>
        </div>
      </div>

      {isPending ? (
        <>
          <p className="text-sm text-muted-foreground">On cherche les films qui collent à votre soirée…</p>
          <FilmGridSkeleton />
        </>
      ) : isError ? (
        <div className="space-y-4">
          <p className="text-destructive">{errorMessage(error)}</p>
          <Button variant="outline" onClick={() => refetch()}>
            <RefreshCw aria-hidden /> Réessayer
          </Button>
        </div>
      ) : data.films.length === 0 ? (
        <p className="text-muted-foreground">
          Aucun film ne correspond à toutes ces envies. Essayez d’élargir l’époque ou la durée.
        </p>
      ) : (
        <>
          <p className="text-sm text-muted-foreground">
            {data.films.length} films ·{' '}
            {data.profileIsEmpty
              ? 'classés selon vos réponses (importez votre Letterboxd pour les personnaliser).'
              : 'le chiffre combine votre affinité et vos réponses (sur 100).'}
          </p>
          <FilmGrid films={data.films} />
        </>
      )}
    </div>
  )
}
