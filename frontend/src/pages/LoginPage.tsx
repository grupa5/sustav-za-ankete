import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { AuthLayout } from '../components/AuthLayout'
import { FormField } from '../components/FormField'
import { validateEmail } from '../validation'

interface LoginLocationState {
  registeredEmail?: string
}

interface Errors {
  email?: string
  password?: string
}

export function LoginPage() {
  const { login, signedOut } = useAuth()
  const location = useLocation()
  const locationState = (location.state ?? {}) as LoginLocationState

  const formRef = useRef<HTMLFormElement>(null)
  const [email, setEmail] = useState(locationState.registeredEmail ?? '')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [submitCount, setSubmitCount] = useState(0)

  useEffect(() => {
    if (submitCount === 0) return
    formRef.current?.querySelector<HTMLInputElement>('[aria-invalid="true"]')?.focus()
  }, [submitCount])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError(null)

    const clientErrors: Errors = {}
    const emailError = validateEmail(email)
    if (emailError) clientErrors.email = emailError
    if (!password) clientErrors.password = 'Unesite lozinku.'
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) {
      setSubmitCount((count) => count + 1)
      return
    }

    setSubmitting(true)
    try {
      // On success the AuthProvider state changes and PublicOnlyRoute redirects to the home page.
      await login(email, password)
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      setFormError(messageFor(error))
      setPassword('')
      setSubmitting(false)
    }
  }

  return (
    <AuthLayout
      title="Prijava"
      subtitle="Prijavite se emailom i lozinkom."
      footer={
        <>
          Nemate račun? <Link to="/register">Registrirajte se</Link>
        </>
      }
    >
      <form ref={formRef} className="col gap16" onSubmit={handleSubmit} noValidate>
        {locationState.registeredEmail && !formError && (
          <Alert kind="info">Registracija je uspjela. Sada se možete prijaviti.</Alert>
        )}
        {signedOut && !formError && <Alert kind="info">Odjavljeni ste.</Alert>}
        {formError && <Alert kind="error">{formError}</Alert>}

        <FormField
          name="email"
          label="Email"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          error={errors.email}
        />
        <FormField
          name="password"
          label="Lozinka"
          type="password"
          autoComplete="current-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          error={errors.password}
        />

        <button type="submit" className="btn btn-p" disabled={submitting}>
          {submitting ? 'Prijava…' : 'Prijavi se'}
        </button>
      </form>
    </AuthLayout>
  )
}

function messageFor(error: ApiError): string {
  switch (error.code) {
    case 'Auth.InvalidCredentials':
      return 'Neispravan email ili lozinka.'
    case 'Auth.AccountLocked': // the API message contains the unlock time
    case 'Auth.AccountDeactivated':
      return error.message
    default:
      return error.status === 400 ? 'Provjerite unesene podatke.' : error.message
  }
}
