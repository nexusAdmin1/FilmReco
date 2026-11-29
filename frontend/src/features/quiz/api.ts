import { api, unwrap } from '@/lib/api/client'

import type { QuizAnswers } from './types'

export const quizApi = {
  questions: async () => unwrap(await api.GET('/api/quiz')),

  results: async (answers: QuizAnswers, onlyMyPlatforms: boolean) =>
    unwrap(await api.POST('/api/quiz/results', { body: { answers, onlyMyPlatforms } })),
}
