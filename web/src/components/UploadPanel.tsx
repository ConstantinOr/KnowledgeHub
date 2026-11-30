import { useState, type FormEvent } from 'react'
import { ingestDocument } from '../api'

type Props = {
  tenantId: string
}

export function UploadPanel({ tenantId }: Props) {
  const [file, setFile] = useState<File | null>(null)
  const [documentName, setDocumentName] = useState('')
  const [allowedRoles, setAllowedRoles] = useState('')
  const [allowedUserIds, setAllowedUserIds] = useState('')
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setMessage(null)
    setError(null)

    if (!tenantId.trim()) {
      setError('Tenant is required.')
      return
    }
    if (!file) {
      setError('Pick a .txt, .md, or .pdf file.')
      return
    }

    setBusy(true)
    try {
      const result = await ingestDocument({
        file,
        tenantId: tenantId.trim(),
        documentName,
        allowedRoles,
        allowedUserIds,
      })
      setMessage(`Ingested ${result.chunkCount} chunks · ${result.documentId}`)
      setFile(null)
      setDocumentName('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Upload failed')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <header className="panel-header">
        <h2>Ingest</h2>
        <p>.txt / .md / .pdf → overlapping chunks → Qdrant</p>
      </header>

      <form className="stack" onSubmit={onSubmit}>
        <label className="file-field">
          <span>File</span>
          <input
            type="file"
            accept=".txt,.md,.pdf,text/plain,text/markdown,application/pdf"
            onChange={(e) => setFile(e.target.files?.[0] ?? null)}
          />
        </label>

        <label>
          <span>Document name</span>
          <input
            value={documentName}
            onChange={(e) => setDocumentName(e.target.value)}
            placeholder="Optional override"
          />
        </label>

        <label>
          <span>Allowed roles</span>
          <input
            value={allowedRoles}
            onChange={(e) => setAllowedRoles(e.target.value)}
            placeholder="admin,editor — empty = public in tenant"
          />
        </label>

        <label>
          <span>Allowed user IDs</span>
          <input
            value={allowedUserIds}
            onChange={(e) => setAllowedUserIds(e.target.value)}
            placeholder="u1,u2"
          />
        </label>

        <button type="submit" disabled={busy}>
          {busy ? 'Uploading…' : 'Upload & embed'}
        </button>
      </form>

      {message && <p className="ok">{message}</p>}
      {error && <p className="err">{error}</p>}
    </section>
  )
}
