import { Link } from 'react-router'

import { Button } from '@/components/ui/button'

export function NotFoundPage() {
  return (
    <div className="flex flex-col items-center gap-6 py-24 text-center">
      <p className="font-display text-7xl text-primary">404</p>
      <p className="text-muted-foreground">Cette bobine n'existe pas.</p>
      <Button asChild variant="outline">
        <Link to="/">Retour à l'accueil</Link>
      </Button>
    </div>
  )
}
