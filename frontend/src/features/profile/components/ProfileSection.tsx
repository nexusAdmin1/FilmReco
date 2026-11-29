import type { ReactNode } from 'react'

import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { cn } from '@/lib/utils'

interface ProfileSectionProps {
  title: string
  description?: string
  className?: string
  /** Occupe toute la hauteur de la cellule de grille. */
  fill?: boolean
  children: ReactNode
}

export function ProfileSection({ title, description, className, fill = true, children }: ProfileSectionProps) {
  return (
    <Card className={cn(fill && 'h-full', className)}>
      <CardHeader>
        <CardTitle className="font-display text-3xl font-normal">{title}</CardTitle>
        {description && <CardDescription>{description}</CardDescription>}
      </CardHeader>
      <CardContent>{children}</CardContent>
    </Card>
  )
}
