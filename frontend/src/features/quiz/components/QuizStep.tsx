import { motion } from 'motion/react'

import { cn } from '@/lib/utils'

import type { QuizQuestion } from '../types'
import { optionIcons } from './optionIcons'

interface QuizStepProps {
  question: QuizQuestion
  selected?: string
  onSelect: (optionId: string) => void
}

/** Une question : les options sont de grandes cartes cliquables (un clic = réponse + question suivante). */
export function QuizStep({ question, selected, onSelect }: QuizStepProps) {
  return (
    <fieldset>
      <legend className="mb-6 font-display text-3xl tracking-tight sm:text-4xl">{question.title}</legend>
      <div className="grid gap-3 sm:grid-cols-2">
        {question.options.map((option, i) => {
          const Icon = optionIcons[`${question.id}/${option.id}`]
          const isSelected = selected === option.id
          return (
            <motion.button
              key={option.id}
              type="button"
              aria-pressed={isSelected}
              onClick={() => onSelect(option.id)}
              initial={{ opacity: 0, y: 8 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: 0.04 * i }}
              whileTap={{ scale: 0.98 }}
              className={cn(
                'group flex items-start gap-4 rounded-xl border bg-card p-4 text-left transition-colors',
                'hover:border-primary/60 hover:bg-primary/5 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
                isSelected && 'border-primary bg-primary/10',
              )}
            >
              {Icon && (
                <span className="grid size-10 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary transition-colors group-hover:bg-primary group-hover:text-primary-foreground">
                  <Icon className="size-5" aria-hidden />
                </span>
              )}
              <span className="space-y-1">
                <span className="block font-medium">{option.label}</span>
                <span className="block text-sm text-muted-foreground">{option.hint}</span>
              </span>
            </motion.button>
          )
        })}
      </div>
    </fieldset>
  )
}
