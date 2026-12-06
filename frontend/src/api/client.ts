// Single place for talking to the backend API (docs/KONVENCIJE.md §4).

const baseUrl = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')

export type FieldErrors = Record<string, string[]>

/** Error returned by the API as ProblemDetails, or a network failure (status 0). */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | null
  readonly fieldErrors: FieldErrors

  constructor(status: number, message: string, code: string | null = null, fieldErrors: FieldErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT'
  body?: unknown
  accessToken?: string | null
  signal?: AbortSignal
}

interface ProblemDetails {
  title?: string
  code?: string
  errors?: Record<string, string[]>
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (options.accessToken) headers.Authorization = `Bearer ${options.accessToken}`

  let response: Response
  try {
    response = await fetch(`${baseUrl}${path}`, {
      method: options.method ?? 'GET',
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'Poslužitelj nije dostupan. Provjerite vezu i pokušajte ponovno.')
  }

  if (response.ok) {
    if (response.status === 204) return undefined as T
    return (await response.json()) as T
  }

  throw await toApiError(response)
}

async function toApiError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {}
  try {
    problem = (await response.json()) as ProblemDetails
  } catch {
    // 401/403 from the JWT middleware come without a body.
  }

  return new ApiError(
    response.status,
    problem.title ?? defaultMessage(response.status),
    problem.code ?? null,
    normalizeFieldErrors(problem.errors),
  )
}

// Validation errors come with camelCase keys (FluentValidation) or PascalCase keys (model binding).
function normalizeFieldErrors(errors: ProblemDetails['errors']): FieldErrors {
  if (!errors) return {}
  return Object.fromEntries(
    Object.entries(errors).map(([key, messages]) => [key.charAt(0).toLowerCase() + key.slice(1), messages]),
  )
}

function defaultMessage(status: number): string {
  switch (status) {
    case 401:
      return 'Niste prijavljeni ili je sesija istekla.'
    case 403:
      return 'Nemate ovlasti za ovu radnju.'
    case 404:
      return 'Traženi podatak ne postoji.'
    default:
      return 'Došlo je do pogreške. Pokušajte ponovno.'
  }
}
