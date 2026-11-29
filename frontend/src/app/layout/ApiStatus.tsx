import { useQuery } from '@tanstack/react-query'

import { api, unwrap } from '@/lib/api/client'
import { cn } from '@/lib/utils'

/** Petit témoin de connexion au backend, affiché dans le pied de page. */
export function ApiStatus() {
  const { isSuccess, isError } = useQuery({
    queryKey: ['health'],
    queryFn: async () => unwrap(await api.GET('/api/health')),
    refetchInterval: 30_000,
  })

  const label = isSuccess ? 'API connectée' : isError ? 'API injoignable' : 'Connexion…'

  return (
    <span className="flex items-center gap-2" role="status">
      <span
        aria-hidden
        className={cn(
          'size-2 rounded-full bg-muted-foreground',
          isSuccess && 'bg-emerald-400 shadow-[0_0_8px] shadow-emerald-400/60',
          isError && 'bg-destructive',
        )}
      />
      {label}
    </span>
  )
}
