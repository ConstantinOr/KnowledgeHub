import { useState } from 'react'
import type { AccessContext } from './api'
import { AccessBar } from './components/AccessBar'
import { ChatPanel } from './components/ChatPanel'
import { UploadPanel } from './components/UploadPanel'

const initialAccess: AccessContext = {
  tenantId: 'acme',
  userId: '',
  roles: '',
}

export default function App() {
  const [access, setAccess] = useState<AccessContext>(initialAccess)

  return (
    <div className="app">
      <header className="hero">
        <p className="brand">KnowledgeHub</p>
        <h1>Local RAG console</h1>
        <p className="lede">
          Ingest text, filter by tenant/ACL, get grounded answers from Ollama.
        </p>
      </header>

      <AccessBar value={access} onChange={setAccess} />

      <main className="layout">
        <UploadPanel tenantId={access.tenantId} />
        <ChatPanel access={access} />
      </main>
    </div>
  )
}
