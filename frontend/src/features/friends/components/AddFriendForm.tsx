import { FileArchive, LoaderCircle, UserPlus } from 'lucide-react'
import { useId, useRef, useState, type FormEvent } from 'react'

import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { errorMessage } from '@/lib/api/client'

import { useAddFriend } from '../hooks/queries'

const MAX_SIZE_MB = 25
const MAX_NAME = 60

/** Un prénom + l'export ZIP Letterboxd de l'ami. */
export function AddFriendForm({ onAdded }: { onAdded: (id: string) => void }) {
  const nameId = useId()
  const fileRef = useRef<HTMLInputElement>(null)
  const [name, setName] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [localError, setLocalError] = useState<string | null>(null)
  const add = useAddFriend()

  function pick(selected: File | undefined) {
    setLocalError(null)
    if (!selected) return
    if (!selected.name.toLowerCase().endsWith('.zip')) {
      setLocalError('Choisissez le fichier .zip exporté depuis Letterboxd.')
      return
    }
    if (selected.size > MAX_SIZE_MB * 1024 * 1024) {
      setLocalError(`Le fichier dépasse ${MAX_SIZE_MB} Mo.`)
      return
    }
    setFile(selected)
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    if (!name.trim() || !file) return
    add.mutate(
      { name: name.trim(), file },
      {
        onSuccess: (friend) => {
          setName('')
          setFile(null)
          if (fileRef.current) fileRef.current.value = ''
          onAdded(friend.id)
        },
      },
    )
  }

  const error = localError ?? (add.isError ? errorMessage(add.error) : null)

  return (
    <form onSubmit={submit} className="space-y-3 rounded-xl border bg-card p-4">
      <p className="flex items-center gap-2 text-sm font-medium">
        <UserPlus className="size-4 text-primary" aria-hidden /> Ajouter un ami
      </p>
      <label htmlFor={nameId} className="sr-only">
        Prénom
      </label>
      <Input id={nameId} placeholder="Prénom" value={name} maxLength={MAX_NAME} onChange={(e) => setName(e.target.value)} />
      <input ref={fileRef} type="file" accept=".zip,application/zip" className="sr-only" tabIndex={-1} onChange={(e) => pick(e.target.files?.[0])} />
      <Button type="button" variant="outline" className="w-full justify-start" onClick={() => fileRef.current?.click()}>
        <FileArchive aria-hidden />
        <span className="truncate">{file ? file.name : 'Son export Letterboxd (.zip)'}</span>
      </Button>
      {error && <p className="text-sm text-destructive">{error}</p>}
      <Button type="submit" className="w-full" disabled={!name.trim() || !file || add.isPending}>
        {add.isPending ? <LoaderCircle className="animate-spin" aria-hidden /> : <UserPlus aria-hidden />}
        Ajouter
      </Button>
      <p className="text-xs text-muted-foreground">
        Son export reste chez vous : il sert seulement à croiser vos goûts, et ses films ne se mélangent pas aux vôtres.
      </p>
    </form>
  )
}
