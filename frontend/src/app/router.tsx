import { createBrowserRouter } from 'react-router'

import { NotFoundPage } from './layout/NotFoundPage'
import { RootLayout } from './layout/RootLayout'

// Chaque feature est chargée à la demande (un bundle JS par page).
export const router = createBrowserRouter([
  {
    path: '/',
    element: <RootLayout />,
    children: [
      { index: true, lazy: () => import('@/features/profile').then((m) => ({ Component: m.ProfilePage })) },
      { path: 'suggestions', lazy: () => import('@/features/suggestions').then((m) => ({ Component: m.SuggestionsPage })) },
      { path: 'recherche', lazy: () => import('@/features/search').then((m) => ({ Component: m.SearchPage })) },
      { path: 'questionnaire', lazy: () => import('@/features/quiz').then((m) => ({ Component: m.QuizPage })) },
      { path: 'a-voir', lazy: () => import('@/features/watchlist').then((m) => ({ Component: m.WatchlistPage })) },
      { path: 'sorties', lazy: () => import('@/features/releases').then((m) => ({ Component: m.ReleasesPage })) },
      { path: 'a-deux', lazy: () => import('@/features/friends').then((m) => ({ Component: m.TogetherPage })) },
      { path: 'personne/:id', lazy: () => import('@/features/person').then((m) => ({ Component: m.PersonPage })) },
      { path: 'plateformes', lazy: () => import('@/features/platforms').then((m) => ({ Component: m.PlatformsPage })) },
      { path: 'import', lazy: () => import('@/features/import').then((m) => ({ Component: m.ImportPage })) },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
