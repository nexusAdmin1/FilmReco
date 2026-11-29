import { FileArchive, LoaderCircle, Upload } from 'lucide-react'
import { motion } from 'motion/react'
import { useId, useRef, useState, type DragEvent } from 'react'

import { errorMessage } from '@/lib/api/client'
import { cn } from '@/lib/utils'

import { useUploadExport } from '../hooks/queries'

const MAX_SIZE_MB = 25

interface ImportDropzoneProps {
  compact?: boolean
}

/** Zone de dépôt du ZIP Letterboxd (glisser-déposer ou clic). */
export function ImportDropzone({ compact = false }: ImportDropzoneProps) {
  const inputId = useId()
  const inputRef = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)
  const [localError, setLocalError] = useState<string | null>(null)
  const upload = useUploadExport()

  function send(file: File | undefined) {
    if (!file) return
    setLocalError(null)
    if (!file.name.toLowerCase().endsWith('.zip')) {
      setLocalError('Choisissez le fichier .zip exporté depuis Letterboxd.')
      return
    }
    if (file.size > MAX_SIZE_MB * 1024 * 1024) {
      setLocalError(`Le fichier dépasse ${MAX_SIZE_MB} Mo.`)
      return
    }
    upload.mutate(file)
  }

  function onDrop(event: DragEvent) {
    event.preventDefault()
    setDragging(false)
    send(event.dataTransfer.files[0])
  }

  const error = localError ?? (upload.isError ? errorMessage(upload.error) : null)

  return (
    <div className="space-y-3">
      <motion.label
        htmlFor={inputId}
        onDragOver={(e) => {
          e.preventDefault()
          setDragging(true)
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={onDrop}
        animate={{ scale: dragging ? 1.01 : 1 }}
        className={cn(
          'group flex cursor-pointer flex-col items-center justify-center gap-4 rounded-xl border-2 border-dashed bg-card/40 text-center transition-colors',
          'hover:border-primary/60 hover:bg-card/70 focus-within:ring-[3px] focus-within:ring-ring',
          compact ? 'px-6 py-6 sm:flex-row sm:text-left' : 'px-6 py-16',
          dragging && 'border-primary bg-primary/5',
          upload.isPending && 'pointer-events-none opacity-70',
        )}
      >
        <div className="rounded-full bg-primary/10 p-4 text-primary transition-transform group-hover:scale-105">
          {upload.isPending ? (
            <LoaderCircle className="size-6 animate-spin" aria-hidden />
          ) : compact ? (
            <Upload className="size-6" aria-hidden />
          ) : (
            <FileArchive className="size-7" aria-hidden />
          )}
        </div>
        <div className="space-y-1">
          <p className="font-medium">
            {upload.isPending
              ? 'Lecture de l’export…'
              : compact
                ? 'Réimporter un export plus récent'
                : 'Déposez votre export Letterboxd ici'}
          </p>
          <p className="text-sm text-muted-foreground">
            Fichier .zip, {MAX_SIZE_MB} Mo maximum.{' '}
            {!compact && 'Sur Letterboxd : Settings › Data › Export your data.'}
          </p>
        </div>
        <input
          ref={inputRef}
          id={inputId}
          type="file"
          accept=".zip,application/zip"
          className="sr-only"
          onChange={(e) => {
            send(e.target.files?.[0])
            e.target.value = ''
          }}
        />
      </motion.label>

      {error && (
        <p role="alert" className="text-sm text-destructive">
          {error}
        </p>
      )}
    </div>
  )
}
