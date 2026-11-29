import { useSyncExternalStore } from 'react'

/**
 * Préférence « seulement ce qui est dispo sur mes plateformes », mémorisée dans le navigateur.
 * Simple confort d'affichage : si le stockage est indisponible (navigation privée…), on retombe sur « non ».
 */
const KEY = 'filmreco:only-my-platforms'
const listeners = new Set<() => void>()

function read(): boolean {
  try {
    return localStorage.getItem(KEY) === '1'
  } catch {
    return false
  }
}

let current = read()

function write(value: boolean) {
  current = value
  try {
    localStorage.setItem(KEY, value ? '1' : '0')
  } catch {
    // stockage indisponible : la préférence ne vaut que pour cet onglet
  }
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function useOnlyMyPlatforms() {
  const value = useSyncExternalStore(subscribe, () => current, () => false)
  return [value, write] as const
}
