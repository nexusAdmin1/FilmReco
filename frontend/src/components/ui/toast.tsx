import { AnimatePresence, motion } from 'motion/react'
import { useSyncExternalStore } from 'react'

/** Petites notifications éphémères (« Ajouté à À voir · Annuler »), sans dépendance. */
interface Toast {
  id: number
  message: string
  action?: { label: string; onClick: () => void }
}

let toasts: Toast[] = []
let nextId = 1
const listeners = new Set<() => void>()
const emit = () => listeners.forEach((l) => l())

export function toast(message: string, action?: Toast['action']) {
  const id = nextId++
  toasts = [...toasts.slice(-2), { id, message, action }]
  emit()
  setTimeout(() => dismiss(id), 5000)
}

function dismiss(id: number) {
  toasts = toasts.filter((t) => t.id !== id)
  emit()
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function Toaster() {
  const items = useSyncExternalStore(subscribe, () => toasts, () => toasts)

  return (
    <div
      aria-live="polite"
      className="pointer-events-none fixed inset-x-0 bottom-4 z-[60] flex flex-col items-center gap-2 px-4"
    >
      <AnimatePresence initial={false}>
        {items.map((t) => (
          <motion.div
            key={t.id}
            layout
            initial={{ opacity: 0, y: 16, scale: 0.96 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 8, scale: 0.96 }}
            className="pointer-events-auto flex max-w-md items-center gap-4 rounded-lg border bg-card px-4 py-3 text-sm shadow-lg"
          >
            <span>{t.message}</span>
            {t.action && (
              <button
                type="button"
                className="font-medium text-primary underline-offset-4 hover:underline"
                onClick={() => {
                  t.action?.onClick()
                  dismiss(t.id)
                }}
              >
                {t.action.label}
              </button>
            )}
          </motion.div>
        ))}
      </AnimatePresence>
    </div>
  )
}
