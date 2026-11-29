import { useState } from 'react'
import { Link } from 'react-router-dom'
import { roleLabels } from '../api/users'
import { useAuth } from '../auth/useAuth'

export function Header() {
  const { user, logout } = useAuth()
  const [loggingOut, setLoggingOut] = useState(false)

  async function handleLogout() {
    setLoggingOut(true)
    await logout() // ProtectedRoute redirects to the login page once the session has ended
  }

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
          <button type="button" className="btn btn-sm" onClick={handleLogout} disabled={loggingOut}>
            {loggingOut ? 'Odjava…' : 'Odjava'}
          </button>
        </div>
      )}
    </header>
  )
}
