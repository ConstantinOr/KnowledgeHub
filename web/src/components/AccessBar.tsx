import type { AccessContext } from '../api'

type Props = {
  value: AccessContext
  onChange: (next: AccessContext) => void
}

export function AccessBar({ value, onChange }: Props) {
  return (
    <section className="access-bar" aria-label="Access context">
      <label>
        <span>Tenant</span>
        <input
          value={value.tenantId}
          onChange={(e) => onChange({ ...value, tenantId: e.target.value })}
          placeholder="acme"
          required
        />
      </label>
      <label>
        <span>User ID</span>
        <input
          value={value.userId}
          onChange={(e) => onChange({ ...value, userId: e.target.value })}
          placeholder="u1"
        />
      </label>
      <label>
        <span>Roles</span>
        <input
          value={value.roles}
          onChange={(e) => onChange({ ...value, roles: e.target.value })}
          placeholder="viewer,editor"
        />
      </label>
    </section>
  )
}
