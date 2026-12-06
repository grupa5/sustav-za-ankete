import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './useAuth'

function FullPageLoader() {
  return (
    <main className="center" aria-busy="true">
      <p className="muted">Učitavanje…</p>
    </main>
  )
}

/** Pages for signed-in users; everyone else is sent to the login page. */
export function ProtectedRoute() {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') return <FullPageLoader />
  if (status === 'anonymous') return <Navigate to="/login" replace state={{ from: location.pathname }} />
  return <Outlet />
}

/** Login and registration pages; signed-in users go straight to the home page. */
export function PublicOnlyRoute() {
  const { status } = useAuth()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from

  if (status === 'loading') return <FullPageLoader />
  if (status === 'authenticated') return <Navigate to={from ?? '/'} replace />
  return <Outlet />
}

/** Pages that need a permission (e.g. the admin user list); others are sent to the home page. */
export function PermissionRoute({ permission }: { permission: string }) {
  const { permissions } = useAuth()
  if (!permissions.includes(permission)) return <Navigate to="/" replace />
  return <Outlet />
}
