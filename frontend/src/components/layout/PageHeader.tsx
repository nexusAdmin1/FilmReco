import type { ReactNode } from 'react'

interface PageHeaderProps {
  eyebrow?: string
  title: string
  description?: ReactNode
}

/** En-tête commun à toutes les pages des features. */
export function PageHeader({ eyebrow, title, description }: PageHeaderProps) {
  return (
    <header className="mb-10 max-w-2xl space-y-3">
      {eyebrow && <p className="text-xs font-medium tracking-[0.2em] text-primary uppercase">{eyebrow}</p>}
      <h1 className="font-display text-5xl leading-none tracking-tight sm:text-6xl">{title}</h1>
      {description && <p className="text-lg text-muted-foreground">{description}</p>}
    </header>
  )
}
