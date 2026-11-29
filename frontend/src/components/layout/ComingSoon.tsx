import type { LucideIcon } from 'lucide-react'

import { Badge } from '@/components/ui/badge'
import { Card, CardContent } from '@/components/ui/card'

interface ComingSoonProps {
  icon: LucideIcon
  step: number
  children: React.ReactNode
}

/** Encart provisoire pour une fonctionnalité pas encore construite. */
export function ComingSoon({ icon: Icon, step, children }: ComingSoonProps) {
  return (
    <Card className="border-dashed bg-card/50">
      <CardContent className="flex items-start gap-4">
        <div className="rounded-lg bg-primary/10 p-3 text-primary">
          <Icon className="size-5" aria-hidden />
        </div>
        <div className="space-y-2">
          <Badge variant="outline">Étape {step} de la feuille de route</Badge>
          <p className="text-sm text-muted-foreground">{children}</p>
        </div>
      </CardContent>
    </Card>
  )
}
