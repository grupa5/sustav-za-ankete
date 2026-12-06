import { Navigate, Route, Routes } from 'react-router-dom'
import { permissions } from './api/users'
import { PermissionRoute, ProtectedRoute, PublicOnlyRoute } from './auth/routes'
import { HomePage } from './pages/HomePage'
import { LoginPage } from './pages/LoginPage'
import { ProfilePage } from './pages/ProfilePage'
import { RegisterPage } from './pages/RegisterPage'
import { UsersPage } from './pages/UsersPage'

function App() {
  return (
    <Routes>
      <Route element={<PublicOnlyRoute />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
      </Route>
      <Route element={<ProtectedRoute />}>
        <Route path="/" element={<HomePage />} />
        <Route element={<PermissionRoute permission={permissions.editOwnProfile} />}>
          <Route path="/profile" element={<ProfilePage />} />
        </Route>
        <Route element={<PermissionRoute permission={permissions.manageUserRoles} />}>
          <Route path="/users" element={<UsersPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
