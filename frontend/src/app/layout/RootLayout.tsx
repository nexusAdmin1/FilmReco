import { Clapperboard } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { lazy, Suspense, useState } from 'react'
import { Link, NavLink, useLocation, useOutlet } from 'react-router'

import { useFilmSheet } from '@/components/film/useFilmSheet'
import { Toaster } from '@/components/ui/toast'

import { cn } from '@/lib/utils'

import { ApiStatus } from './ApiStatus'
import { navigation } from './navigation'

// La fiche film n'est téléchargée qu'à la première ouverture.
const FilmSheet = lazy(() => import('@/features/film-details').then((m) => ({ default: m.FilmSheet })))

export function RootLayout() {
  const location = useLocation()
  const outlet = useOutlet()
  const { filmId } = useFilmSheet()
  // Une fois chargée, la fiche reste montée pour que l'animation de fermeture se joue.
  const [sheetLoaded, setSheetLoaded] = useState(false)
  if (filmId !== null && !sheetLoaded) setSheetLoaded(true)

  return (
    <div className="flex min-h-dvh flex-col">
      <header className="sticky top-0 z-40 border-b bg-background/70 backdrop-blur-xl">
        <div className="mx-auto flex h-16 max-w-6xl items-center gap-3 px-4 sm:gap-8 sm:px-6">
          <Link to="/" className="flex items-center gap-2 text-foreground">
            <Clapperboard className="size-5 text-primary" aria-hidden />
            <span className="sr-only sm:hidden">FilmReco</span>
            <span className="hidden font-display text-2xl tracking-tight sm:inline">FilmReco</span>
          </Link>

          {/* Pleine hauteur : le soulignement de l'onglet actif reste dans la barre (sinon overflow-x-auto fait apparaître une barre de défilement verticale). */}
          <nav
            aria-label="Navigation principale"
            className="flex min-w-0 flex-1 items-stretch gap-1 self-stretch overflow-x-auto overflow-y-hidden [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
          >
            {navigation.map(({ to, label, icon: Icon, end, compact }, i) => (
              <NavLink
                key={to}
                to={to}
                end={end}
                aria-label={label}
                title={compact ? label : undefined}
                className={({ isActive }) =>
                  cn(
                    'relative flex items-center gap-2 rounded-md px-3 text-sm whitespace-nowrap text-muted-foreground transition-colors hover:text-foreground',
                    isActive && 'text-foreground',
                    // Les réglages (plateformes, import) sont poussés à droite.
                    compact && !navigation[i - 1]?.compact && 'ml-auto',
                    'px-2.5 lg:px-3',
                  )
                }
              >
                {({ isActive }) => (
                  <>
                    <Icon className="size-4" aria-hidden />
                    {!compact && <span className="hidden lg:inline">{label}</span>}
                    {isActive && (
                      <motion.span
                        layoutId="nav-indicator"
                        className="absolute inset-x-2 bottom-0 h-0.5 rounded-full bg-primary"
                        transition={{ type: 'spring', stiffness: 500, damping: 40 }}
                      />
                    )}
                  </>
                )}
              </NavLink>
            ))}
          </nav>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl flex-1 px-6 py-12">
        <AnimatePresence mode="wait">
          <motion.div
            key={location.pathname}
            initial={{ opacity: 0, y: 8 }}
            animate={{ opacity: 1, y: 0 }}
            exit={{ opacity: 0, y: -8 }}
            transition={{ duration: 0.2, ease: 'easeOut' }}
          >
            {outlet}
          </motion.div>
        </AnimatePresence>
      </main>

      {sheetLoaded && (
        <Suspense fallback={null}>
          <FilmSheet />
        </Suspense>
      )}
      <Toaster />

      <footer className="border-t">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-2 px-6 py-4 text-xs text-muted-foreground">
          <span>
            Ce produit utilise l’API TMDB mais n’est ni approuvé ni certifié par{' '}
            <a href="https://www.themoviedb.org" target="_blank" rel="noreferrer" className="underline-offset-4 hover:underline">
              TMDB
            </a>
            .
          </span>
          <ApiStatus />
        </div>
      </footer>
    </div>
  )
}
