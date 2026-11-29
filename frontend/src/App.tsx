import { Link, Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { Alert } from './components/Alert'
import { AuthLayout } from './components/AuthLayout'
import { RegisterPage } from './pages/RegisterPage'

// Temporary page until the login form is added (SCRUM-556).
function LoginPlaceholder() {
  const location = useLocation()
  const registered = Boolean((location.state as { registeredEmail?: string } | null)?.registeredEmail)

  return (
    <AuthLayout title="Prijava" footer={<Link to="/register">Registracija</Link>}>
      {registered && <Alert kind="info">Registracija je uspjela. Sada se možete prijaviti.</Alert>}
      <p className="muted">Prijava će uskoro biti dostupna.</p>
    </AuthLayout>
  )
}

function App() {
  return (
    <Routes>
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/login" element={<LoginPlaceholder />} />
      <Route path="*" element={<Navigate to="/register" replace />} />
    </Routes>
  )
}

export default App
