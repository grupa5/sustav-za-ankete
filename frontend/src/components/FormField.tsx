import type { InputHTMLAttributes } from 'react'

interface FormFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'id' | 'name'> {
  name: string
  label: string
  error?: string | null
  hint?: string
}

export function FormField({ name, label, error, hint, ...inputProps }: FormFieldProps) {
  const id = `field-${name}`
  const hintId = hint ? `${id}-hint` : undefined
  const errorId = error ? `${id}-error` : undefined
  const describedBy = [hintId, errorId].filter(Boolean).join(' ') || undefined

  return (
    <div className="col">
      <label className="lbl" htmlFor={id}>
        {label}
      </label>
      <input
        id={id}
        name={name}
        className={error ? 'inp bad' : 'inp'}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        {...inputProps}
      />
      {hint && !error && (
        <p id={hintId} className="sm muted">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} className="errt">
          {error}
        </p>
      )}
    </div>
  )
}
