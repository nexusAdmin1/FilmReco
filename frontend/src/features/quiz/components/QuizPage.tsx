import { ArrowLeft, RefreshCw } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { useState } from 'react'

import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/button'
import { Progress } from '@/components/ui/progress'
import { Skeleton } from '@/components/ui/skeleton'
import { errorMessage } from '@/lib/api/client'

import { useQuizAnswers, useQuizQuestions } from '../hooks/useQuiz'
import type { QuizQuestion } from '../types'
import { QuizResults } from './QuizResults'
import { QuizStep } from './QuizStep'

export function QuizPage() {
  const { data: questions, isPending, isError, error, refetch } = useQuizQuestions()

  return (
    <>
      <PageHeader
        eyebrow="Questionnaire"
        title={'Une envie particulière\u00a0?'}
        description="Cinq questions sur votre soirée. Vos réponses orientent le choix, votre profil Letterboxd fait le reste."
      />
      {isPending ? (
        <Skeleton className="h-72 max-w-3xl rounded-xl" />
      ) : isError ? (
        <div className="space-y-4">
          <p className="text-destructive">{errorMessage(error)}</p>
          <Button variant="outline" onClick={() => refetch()}>
            <RefreshCw aria-hidden /> Réessayer
          </Button>
        </div>
      ) : (
        <Quiz questions={questions} />
      )}
    </>
  )
}

function Quiz({ questions }: { questions: QuizQuestion[] }) {
  const { answers, answeredCount, complete, answer, back, restart } = useQuizAnswers(questions)

  // Sens de l'animation : vers la gauche quand on avance, vers la droite quand on recule.
  // (mise à jour pendant le rendu quand la valeur change : motif recommandé par React plutôt qu'un effet)
  const [step, setStep] = useState({ count: answeredCount, direction: 1 })
  if (step.count !== answeredCount) {
    setStep({ count: answeredCount, direction: answeredCount > step.count ? 1 : -1 })
  }
  const { direction } = step

  if (complete) {
    return <QuizResults questions={questions} answers={answers} onEdit={back} onRestart={restart} />
  }

  const question = questions[answeredCount]!
  const percent = Math.round((answeredCount / questions.length) * 100)

  return (
    <div className="max-w-3xl">
      <div className="mb-8 flex items-center gap-4">
        <Button variant="ghost" size="sm" onClick={back} disabled={answeredCount === 0} aria-label="Question précédente">
          <ArrowLeft aria-hidden /> Retour
        </Button>
        <Progress value={percent} className="flex-1" aria-label="Progression du questionnaire" />
        <span className="text-sm text-muted-foreground tabular-nums">
          {answeredCount + 1} / {questions.length}
        </span>
      </div>

      <div className="overflow-hidden">
        <AnimatePresence mode="wait" initial={false} custom={direction}>
          <motion.div
            key={question.id}
            custom={direction}
            variants={{
              enter: (d: number) => ({ opacity: 0, x: 40 * d }),
              center: { opacity: 1, x: 0 },
              exit: (d: number) => ({ opacity: 0, x: -40 * d }),
            }}
            initial="enter"
            animate="center"
            exit="exit"
            transition={{ duration: 0.22, ease: 'easeOut' }}
          >
            <QuizStep question={question} onSelect={(optionId) => answer(question.id, optionId)} />
          </motion.div>
        </AnimatePresence>
      </div>
    </div>
  )
}
