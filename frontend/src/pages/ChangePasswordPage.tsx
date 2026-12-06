import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { passwordApi } from '../api/password'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { FormField } from '../components/FormField'
import { Header } from '../components/Header'
import { rules, validatePassword } from '../validation'

interface ChangePasswordForm {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

type Field = keyof ChangePasswordForm
type Errors = Partial<Record<Field, string>>

const emptyForm: ChangePasswordForm = { currentPassword: '', newPassword: '', confirmPassword: '' }

// API error codes that belong to a specific field (SCRUM-519 API contract).
const errorField: Record<string, Field> = {
  'Password.InvalidCurrentPassword': 'currentPassword',
  'Password.SameAsCurrent': 'newPassword',
  'Password.TooShort': 'newPassword',
}

function validate(form: ChangePasswordForm): Errors {
  const errors: Errors = {}

  if (!form.currentPassword) errors.currentPassword = 'Unesite trenutnu lozinku.'

  if (!form.newPassword) {
    errors.newPassword = 'Unesite novu lozinku.'
  } else {
    const newPasswordError = validatePassword(form.newPassword)
    if (newPasswordError) errors.newPassword = newPasswordError
    else if (form.newPassword === form.currentPassword)
      errors.newPassword = 'Nova lozinka mora se razlikovati od trenutne.'
  }

  // The confirmation is checked only on the client; the API never receives it.
  if (!form.confirmPassword) errors.confirmPassword = 'Ponovite novu lozinku.'
  else if (form.confirmPassword !== form.newPassword) errors.confirmPassword = 'Lozinke se ne podudaraju.'

  return errors
}

// SOLID – S (Single Responsibility): stranica upravlja samo formom (unos, poruke, stanje slanja); poziv API-ja je u passwordApi, tokeni u authorizedRequest, a pravila duljine u validation.ts.
export function ChangePasswordPage() {
  const { authorizedRequest } = useAuth()
  const formRef = useRef<HTMLFormElement>(null)
  const [form, setForm] = useState<ChangePasswordForm>(emptyForm)
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [changed, setChanged] = useState(false)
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
    setChanged(false)
    if (errors[field]) setErrors((current) => ({ ...current, [field]: undefined }))
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError(null)
    setChanged(false)

    const clientErrors = validate(form)
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) {
      setSubmitCount((count) => count + 1)
      return
    }

    setSubmitting(true)
    try {
      await authorizedRequest((token) => passwordApi.change(token, form.currentPassword, form.newPassword))
      // The user stays signed in; only the form is cleared.
      setForm(emptyForm)
      setErrors({})
      setChanged(true)
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      const field = error.code ? errorField[error.code] : undefined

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
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>Promjena lozinke</h1>
          <p className="muted">Za potvrdu promjene unesite svoju trenutnu lozinku.</p>
        </div>

        <section className="card" aria-labelledby="change-password-title">
          <h2 id="change-password-title">Nova lozinka</h2>
          <form ref={formRef} className="col gap16" onSubmit={handleSubmit} noValidate>
            {formError && <Alert kind="error">{formError}</Alert>}
            {changed && <Alert kind="info">Lozinka je promijenjena.</Alert>}

            <FormField
              name="currentPassword"
              label="Trenutna lozinka"
              type="password"
              autoComplete="current-password"
              value={form.currentPassword}
              onChange={handleChange}
              error={errors.currentPassword}
            />
            <FormField
              name="newPassword"
              label="Nova lozinka"
              type="password"
              autoComplete="new-password"
              value={form.newPassword}
              onChange={handleChange}
              error={errors.newPassword}
              hint={`Najmanje ${rules.passwordMinLength} znakova`}
            />
            <FormField
              name="confirmPassword"
              label="Potvrda nove lozinke"
              type="password"
              autoComplete="new-password"
              value={form.confirmPassword}
              onChange={handleChange}
              error={errors.confirmPassword}
            />

            <div>
              <button type="submit" className="btn btn-p" disabled={submitting}>
                {submitting ? 'Spremanje…' : 'Promijeni lozinku'}
              </button>
            </div>
          </form>
        </section>
      </main>
    </>
  )
}
