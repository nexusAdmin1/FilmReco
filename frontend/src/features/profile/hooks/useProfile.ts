import { useQuery } from '@tanstack/react-query'

import { profileApi } from '../api'

export function useProfile() {
  return useQuery({ queryKey: ['profile'], queryFn: profileApi.get })
}

/** Rangé sous 'profile' : rechargé avec lui quand une marque « Déjà vu » change la bibliothèque. */
export function useStats() {
  return useQuery({ queryKey: ['profile', 'stats'], queryFn: profileApi.stats })
}
