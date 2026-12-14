import { useState } from 'react'
import { Link, NavLink } from 'react-router-dom'
import { viewAuditLogsPermission } from '../api/auditLogs'
import { changeOwnPasswordPermission } from '../api/password'
import { createSurveysPermission } from '../api/surveys'
import { permissions, roleLabels } from '../api/users'
import { useAuth } from '../auth/useAuth'

export function Header() {
  const { user, permissions: granted, logout } = useAuth()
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
        {user && (
          <nav className="nav" aria-label="Glavna navigacija">
            <NavLink to="/" end>
              Početna
            </NavLink>
            {granted.includes(permissions.editOwnProfile) && <NavLink to="/profile">Moj profil</NavLink>}
            {granted.includes(changeOwnPasswordPermission) && <NavLink to="/change-password">Promjena lozinke</NavLink>}
            {granted.includes(permissions.manageUserRoles) && (
              <NavLink to="/users" end>
                Korisnici
              </NavLink>
            )}
            {granted.includes(permissions.importUsers) && <NavLink to="/users/import">Uvoz korisnika</NavLink>}
            {granted.includes(viewAuditLogsPermission) && <NavLink to="/audit-log">Zapisnik aktivnosti</NavLink>}
            {granted.includes(createSurveysPermission) && (
              <NavLink to="/surveys" end>
                Moje ankete
              </NavLink>
            )}
            {granted.includes(createSurveysPermission) && <NavLink to="/surveys/new">Nova anketa</NavLink>}
          </nav>
        )}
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
