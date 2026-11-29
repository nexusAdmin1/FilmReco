import type { ReactNode } from 'react'

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="space-y-4">
      <h3 className="text-xs font-medium tracking-[0.2em] text-primary uppercase">{title}</h3>
      {children}
    </section>
  )
}
