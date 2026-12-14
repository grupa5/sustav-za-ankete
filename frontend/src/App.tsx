import { Navigate, Route, Routes } from 'react-router-dom'
import { viewAuditLogsPermission } from './api/auditLogs'
import { changeOwnPasswordPermission } from './api/password'
import { createSurveysPermission } from './api/surveys'
import { permissions } from './api/users'
import { PermissionRoute, ProtectedRoute, PublicOnlyRoute } from './auth/routes'
import { AuditLogPage } from './pages/AuditLogPage'
import { ChangePasswordPage } from './pages/ChangePasswordPage'
import { CreateSurveyPage } from './pages/CreateSurveyPage'
import { EditSurveyPage } from './pages/EditSurveyPage'
import { HomePage } from './pages/HomePage'
import { ImportUsersPage } from './pages/ImportUsersPage'
import { LoginPage } from './pages/LoginPage'
import { MySurveysPage } from './pages/MySurveysPage'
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
        <Route element={<PermissionRoute permission={changeOwnPasswordPermission} />}>
          <Route path="/change-password" element={<ChangePasswordPage />} />
        </Route>
        <Route element={<PermissionRoute permission={permissions.manageUserRoles} />}>
          <Route path="/users" element={<UsersPage />} />
        </Route>
        <Route element={<PermissionRoute permission={permissions.importUsers} />}>
          <Route path="/users/import" element={<ImportUsersPage />} />
        </Route>
        <Route element={<PermissionRoute permission={viewAuditLogsPermission} />}>
          <Route path="/audit-log" element={<AuditLogPage />} />
        </Route>
        <Route element={<PermissionRoute permission={createSurveysPermission} />}>
          <Route path="/surveys" element={<MySurveysPage />} />
          <Route path="/surveys/new" element={<CreateSurveyPage />} />
          <Route path="/surveys/:id/edit" element={<EditSurveyPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
