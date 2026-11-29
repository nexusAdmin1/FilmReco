import type { components } from '@/lib/api/schema'

export type QuizQuestion = components['schemas']['QuizQuestion']
export type QuizOption = components['schemas']['QuizOption']
/** Identifiant de question → identifiant d'option choisie. */
export type QuizAnswers = Record<string, string>
