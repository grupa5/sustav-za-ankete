import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { roleLabels, usersApi, type UpdateProfileRequest } from '../api/users'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { FormField } from '../components/FormField'
import { Header } from '../components/Header'
import { validateName, validateUsername } from '../validation'

type Field = keyof UpdateProfileRequest
type Errors = Partial<Record<Field, string>>

function validate(form: UpdateProfileRequest): Errors {
  const errors: Errors = {
    firstName: validateName(form.firstName, 'ime') ?? undefined,
    lastName: validateName(form.lastName, 'prezime') ?? undefined,
    username: validateUsername(form.username) ?? undefined,
  }
  return Object.fromEntries(Object.entries(errors).filter(([, message]) => message)) as Errors
}

export function ProfilePage() {
  const { user, authorizedRequest, updateUser } = useAuth()
  const formRef = useRef<HTMLFormElement>(null)
  const [form, setForm] = useState<UpdateProfileRequest>(() => ({
    firstName: user?.firstName ?? '',
    lastName: user?.lastName ?? '',
    username: user?.username ?? '',
  }))
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saved, setSaved] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [submitCount, setSubmitCount] = useState(0)

  // Move focus to the first invalid field after every failed submit.
  useEffect(() => {
    if (submitCount === 0) return
    formRef.current?.querySelector<HTMLInputElement>('[aria-invalid="true"]')?.focus()
  }, [submitCount])

  if (!user) return null

  const unchanged =
    form.firstName.trim() === user.firstName &&
    form.lastName.trim() === user.lastName &&
    form.username.trim() === user.username

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const field = event.target.name as Field
    setForm((current) => ({ ...current, [field]: event.target.value }))
    setSaved(false)
    if (errors[field]) setErrors((current) => ({ ...current, [field]: undefined }))
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError(null)
    setSaved(false)

    const clientErrors = validate(form)
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) {
      setSubmitCount((count) => count + 1)
      return
    }

    const body: UpdateProfileRequest = {
      firstName: form.firstName.trim(),
      lastName: form.lastName.trim(),
      username: form.username.trim(),
    }

    setSubmitting(true)
    try {
      const updated = await authorizedRequest((token) => usersApi.updateMe(token, body))
      updateUser(updated)
      setForm(body)
      setSaved(true)
    } catch (error) {
      if (!(error instanceof ApiError)) throw error

      if (error.code === 'Auth.UsernameTaken') {
        setErrors({ username: error.message })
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
          <h1>Moj profil</h1>
          <p className="muted">Ovdje možete promijeniti ime, prezime i korisničko ime.</p>
        </div>

        <section className="card" aria-labelledby="personal-title">
          <h2 id="personal-title">Osobni podaci</h2>
          <form ref={formRef} className="col gap16" onSubmit={handleSubmit} noValidate>
            {formError && <Alert kind="error">{formError}</Alert>}
            {saved && <Alert kind="info">Podaci su spremljeni.</Alert>}

            <div className="grid2">
              <FormField name="firstName" label="Ime" autoComplete="given-name" value={form.firstName} onChange={handleChange} error={errors.firstName} />
              <FormField name="lastName" label="Prezime" autoComplete="family-name" value={form.lastName} onChange={handleChange} error={errors.lastName} />
            </div>
            <FormField
              name="username"
              label="Korisničko ime"
              autoComplete="username"
              value={form.username}
              onChange={handleChange}
              error={errors.username}
              hint="3–50 znakova: slova, brojke te . _ -"
            />

            <div>
              <button type="submit" className="btn btn-p" disabled={submitting || unchanged}>
                {submitting ? 'Spremanje…' : 'Spremi promjene'}
              </button>
            </div>
          </form>
        </section>

        <section className="card" aria-labelledby="account-title">
          <h2 id="account-title">Podaci računa</h2>
          <dl className="dl">
            <div>
              <dt>Email</dt>
              <dd>{user.email}</dd>
            </div>
            {user.jmbag && (
              <div>
                <dt>JMBAG</dt>
                <dd>{user.jmbag}</dd>
              </div>
            )}
            <div>
              <dt>Uloga</dt>
              <dd>{roleLabels[user.role] ?? user.role}</dd>
            </div>
          </dl>
          <p className="sm muted">Email i JMBAG nije moguće mijenjati. Ulogu dodjeljuje administrator.</p>
        </section>
      </main>
    </>
  )
}
