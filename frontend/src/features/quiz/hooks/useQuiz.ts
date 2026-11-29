import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'

import { useOnlyMyPlatforms } from '@/lib/preferences'

import { quizApi } from '../api'
import type { QuizAnswers, QuizQuestion } from '../types'

export function useQuizQuestions() {
  return useQuery({ queryKey: ['quiz', 'questions'], queryFn: quizApi.questions, staleTime: Infinity })
}

/**
 * Les réponses vivent dans l'URL (?mood=rire&time=court…) : le bouton « retour » du navigateur
 * revient à la question précédente, et on peut recharger ou partager un résultat.
 */
export function useQuizAnswers(questions: QuizQuestion[]) {
  const [params, setParams] = useSearchParams()

  const answers: QuizAnswers = {}
  for (const question of questions) {
    const value = params.get(question.id)
    // On s'arrête à la première question sans réponse valide : les suivantes sont ignorées.
    if (!value || !question.options.some((o) => o.id === value)) break
    answers[question.id] = value
  }

  const answeredCount = Object.keys(answers).length
  const complete = questions.length > 0 && answeredCount === questions.length

  function answer(questionId: string, optionId: string) {
    setParams({ ...answers, [questionId]: optionId })
  }

  /** Revient à la question précédente (efface la dernière réponse). */
  function back() {
    const last = questions[answeredCount - 1]
    if (!last) return
    const { [last.id]: _removed, ...rest } = answers
    setParams(rest)
  }

  function restart() {
    setParams({})
  }

  return { answers, answeredCount, complete, answer, back, restart }
}

export function useQuizResults(answers: QuizAnswers, enabled: boolean) {
  const [onlyMine] = useOnlyMyPlatforms()
  return useQuery({
    queryKey: ['quiz', 'results', answers, onlyMine],
    queryFn: () => quizApi.results(answers, onlyMine),
    enabled,
    staleTime: 10 * 60_000,
  })
}
