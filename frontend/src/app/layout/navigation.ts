import { Bookmark, CalendarDays, Compass, Film, MessageCircleQuestion, MonitorPlay, Search, Upload, Users } from 'lucide-react'

/** `compact` : réglages rangés à droite, en icône seule (le libellé reste lu par les lecteurs d'écran). */
export const navigation = [
  { to: '/', label: 'Mon profil', icon: Film, end: true, compact: false },
  { to: '/suggestions', label: 'Suggestions', icon: Compass, end: false, compact: false },
  { to: '/recherche', label: 'Recherche', icon: Search, end: false, compact: false },
  { to: '/questionnaire', label: 'Questionnaire', icon: MessageCircleQuestion, end: false, compact: false },
  { to: '/sorties', label: 'Sorties', icon: CalendarDays, end: false, compact: false },
  { to: '/a-voir', label: 'À voir', icon: Bookmark, end: false, compact: false },
  { to: '/a-deux', label: 'À deux', icon: Users, end: false, compact: false },
  { to: '/plateformes', label: 'Mes plateformes', icon: MonitorPlay, end: false, compact: true },
  { to: '/import', label: 'Import Letterboxd', icon: Upload, end: false, compact: true },
] as const
