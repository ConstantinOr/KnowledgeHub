export type VectorSearchResult = {
  id: string
  score: number
  content: string
  documentId: string
  documentName: string
  chunkIndex: number
  charStart: number
  charEnd: number
  tenantId: string
  allowedRoles: string[]
  allowedUserIds: string[]
}

export type RagQueryResult = {
  answer: string
  sources: VectorSearchResult[]
}

export type DocumentIngestResult = {
  documentId: string
  chunkCount: number
}

export type AccessContext = {
  tenantId: string
  userId: string
  roles: string
}

export type QueryPayload = {
  query: string
  tenantId: string
  userId?: string
  roles?: string[]
  limit?: number
}

function parseRoles(rolesCsv: string): string[] | undefined {
  const roles = rolesCsv
    .split(',')
    .map((r) => r.trim())
    .filter(Boolean)
  return roles.length > 0 ? roles : undefined
}

async function readError(res: Response): Promise<string> {
  const text = await res.text()
  return text || res.statusText
}

export async function ingestDocument(input: {
  file: File
  tenantId: string
  documentName?: string
  allowedRoles?: string
  allowedUserIds?: string
}): Promise<DocumentIngestResult> {
  const form = new FormData()
  form.append('file', input.file)
  form.append('tenantId', input.tenantId)
  if (input.documentName?.trim()) form.append('documentName', input.documentName.trim())
  if (input.allowedRoles?.trim()) form.append('allowedRoles', input.allowedRoles.trim())
  if (input.allowedUserIds?.trim()) form.append('allowedUserIds', input.allowedUserIds.trim())

  const res = await fetch('/api/documents', { method: 'POST', body: form })
  if (!res.ok) throw new Error(await readError(res))
  return res.json()
}

export async function ragQuery(
  query: string,
  access: AccessContext,
  limit = 5,
): Promise<RagQueryResult> {
  const body: QueryPayload = {
    query,
    tenantId: access.tenantId,
    limit,
  }
  if (access.userId.trim()) body.userId = access.userId.trim()
  const roles = parseRoles(access.roles)
  if (roles) body.roles = roles

  const res = await fetch('/api/rag/query', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  if (!res.ok) throw new Error(await readError(res))
  return res.json()
}
