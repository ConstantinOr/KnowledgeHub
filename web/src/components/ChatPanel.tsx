import { useState, type FormEvent } from 'react'
import { ragQuery, type AccessContext, type VectorSearchResult } from '../api'

type Message = {
  id: string
  role: 'user' | 'assistant'
  text: string
  sources?: VectorSearchResult[]
}

type Props = {
  access: AccessContext
}

export function ChatPanel({ access }: Props) {
  const [input, setInput] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [messages, setMessages] = useState<Message[]>([])

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)

    const query = input.trim()
    if (!query) return
    if (!access.tenantId.trim()) {
      setError('Tenant is required.')
      return
    }

    const userMsg: Message = {
      id: crypto.randomUUID(),
      role: 'user',
      text: query,
    }
    setMessages((prev) => [...prev, userMsg])
    setInput('')
    setBusy(true)

    try {
      const result = await ragQuery(query, access)
      setMessages((prev) => [
        ...prev,
        {
          id: crypto.randomUUID(),
          role: 'assistant',
          text: result.answer,
          sources: result.sources,
        },
      ])
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Query failed')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel chat-panel">
      <header className="panel-header">
        <h2>Ask</h2>
        <p>Retrieve with ACL filter → Ollama answer</p>
      </header>

      <div className="messages" aria-live="polite">
        {messages.length === 0 && (
          <p className="muted">Ask something about ingested docs.</p>
        )}
        {messages.map((m) => (
          <article key={m.id} className={`bubble ${m.role}`}>
            <p>{m.text}</p>
            {m.sources && m.sources.length > 0 && (
              <details>
                <summary>Sources ({m.sources.length})</summary>
                <ul>
                  {m.sources.map((s) => (
                    <li key={s.id}>
                      <strong>{s.documentName}</strong>
                      <span> · chunk {s.chunkIndex} · score {s.score.toFixed(3)}</span>
                      <pre>{s.content}</pre>
                    </li>
                  ))}
                </ul>
              </details>
            )}
          </article>
        ))}
      </div>

      <form className="composer" onSubmit={onSubmit}>
        <textarea
          value={input}
          onChange={(e) => setInput(e.target.value)}
          placeholder="What does the policy say about access?"
          rows={3}
          disabled={busy}
        />
        <button type="submit" disabled={busy}>
          {busy ? 'Thinking…' : 'Send'}
        </button>
      </form>

      {error && <p className="err">{error}</p>}
    </section>
  )
}
