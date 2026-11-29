import { Link } from 'react-router-dom'
import { roleLabels } from '../api/users'
import { useAuth } from '../auth/useAuth'

export function Header() {
  const { user } = useAuth()

  const initials = user ? `${user.firstName.charAt(0)}${user.lastName.charAt(0)}`.toUpperCase() : ''

  return (
    <header className="hdr">
      <div className="hdr-l">
        <Link to="/" className="logo">
          e-Glasanje
        </Link>
      </div>
      {user && (
        <div className="user">
          <span className="av" aria-hidden="true">
            {initials}
          </span>
          <span>
            {user.firstName} {user.lastName} · {roleLabels[user.role] ?? user.role}
          </span>
        </div>
      )}
    </header>
  )
}
