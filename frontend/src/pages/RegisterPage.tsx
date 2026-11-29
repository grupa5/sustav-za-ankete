import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { authApi, type RegisterRequest } from '../api/auth'
import { ApiError } from '../api/client'
import { Alert } from '../components/Alert'
import { AuthLayout } from '../components/AuthLayout'
import { FormField } from '../components/FormField'
import {
  validateEmail,
  validateJmbag,
  validateName,
  validatePassword,
  validateUsername,
} from '../validation'

type Field = keyof RegisterRequest
type Errors = Partial<Record<Field, string>>

const emptyForm: RegisterRequest = {
  firstName: '',
  lastName: '',
  email: '',
  username: '',
  jmbag: '',
  password: '',
}

// Duplicate errors from the API (409) belong to a specific field.
const conflictField: Record<string, Field> = {
  'Auth.EmailTaken': 'email',
  'Auth.UsernameTaken': 'username',
  'Auth.JmbagTaken': 'jmbag',
}

function validate(form: RegisterRequest): Errors {
  const errors: Errors = {
    firstName: validateName(form.firstName, 'ime') ?? undefined,
    lastName: validateName(form.lastName, 'prezime') ?? undefined,
    email: validateEmail(form.email) ?? undefined,
    username: validateUsername(form.username) ?? undefined,
    jmbag: validateJmbag(form.jmbag) ?? undefined,
    password: validatePassword(form.password) ?? undefined,
  }
  return Object.fromEntries(Object.entries(errors).filter(([, message]) => message)) as Errors
}

export function RegisterPage() {
  const navigate = useNavigate()
  const formRef = useRef<HTMLFormElement>(null)
  const [form, setForm] = useState<RegisterRequest>(emptyForm)
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [submitCount, setSubmitCount] = useState(0)

  // Move focus to the first invalid field after every failed submit.
  useEffect(() => {
    if (submitCount === 0) return
    formRef.current?.querySelector<HTMLInputElement>('[aria-invalid="true"]')?.focus()
  }, [submitCount])

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const field = event.target.name as Field
    setForm((current) => ({ ...current, [field]: event.target.value }))
    if (errors[field]) setErrors((current) => ({ ...current, [field]: undefined }))
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError(null)

    const clientErrors = validate(form)
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) {
      setSubmitCount((count) => count + 1)
      return
    }

    setSubmitting(true)
    try {
      await authApi.register({
        ...form,
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: form.email.trim(),
        username: form.username.trim(),
        jmbag: form.jmbag.trim(),
      })
      navigate('/login', { replace: true, state: { registeredEmail: form.email.trim() } })
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      const field = error.code ? conflictField[error.code] : undefined

      if (field) {
        setErrors({ [field]: error.message })
      } else if (Object.keys(error.fieldErrors).length > 0) {
        setErrors(
          Object.fromEntries(
            Object.entries(error.fieldErrors).map(([key, messages]) => [key, messages[0]]),
          ) as Errors,
        )
        setFormError('Provjerite označena polja.')
      } else {
        setFormError(error.message)
      }
      setSubmitCount((count) => count + 1)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <AuthLayout
      title="Registracija"
      subtitle="Izradite račun studenta za sudjelovanje u anketama."
      footer={
        <>
          Već imate račun? <Link to="/login">Prijavite se</Link>
        </>
      }
    >
      <form ref={formRef} className="col gap16" onSubmit={handleSubmit} noValidate>
        {formError && <Alert kind="error">{formError}</Alert>}

        <div className="grid2">
          <FormField name="firstName" label="Ime" autoComplete="given-name" value={form.firstName} onChange={handleChange} error={errors.firstName} />
          <FormField name="lastName" label="Prezime" autoComplete="family-name" value={form.lastName} onChange={handleChange} error={errors.lastName} />
        </div>
        <FormField name="email" label="Email" type="email" autoComplete="email" value={form.email} onChange={handleChange} error={errors.email} />
        <FormField
          name="username"
          label="Korisničko ime"
          autoComplete="username"
          value={form.username}
          onChange={handleChange}
          error={errors.username}
          hint="3–50 znakova: slova, brojke te . _ -"
        />
        <FormField
          name="jmbag"
          label="JMBAG"
          inputMode="numeric"
          maxLength={10}
          value={form.jmbag}
          onChange={handleChange}
          error={errors.jmbag}
          hint="10 znamenki"
        />
        <FormField
          name="password"
          label="Lozinka"
          type="password"
          autoComplete="new-password"
          value={form.password}
          onChange={handleChange}
          error={errors.password}
          hint="Najmanje 5 znakova"
        />

        <button type="submit" className="btn btn-p" disabled={submitting}>
          {submitting ? 'Registracija…' : 'Registriraj se'}
        </button>
      </form>
    </AuthLayout>
  )
}
