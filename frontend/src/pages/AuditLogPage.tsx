import { useEffect, useState, type FormEvent } from 'react'
import {
  auditActionGroups,
  auditActions,
  auditLogPageSize,
  auditLogsApi,
  emptyAuditLogFilters,
  formatOccurredAt,
  type AuditAction,
  type AuditLogFilters,
  type AuditLogPage,
} from '../api/auditLogs'
import { ApiError } from '../api/client'
import { usersApi, type User } from '../api/users'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { Header } from '../components/Header'

type LoadState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; page: AuditLogPage }

export function AuditLogPage() {
  const { authorizedRequest } = useAuth()
  const [draft, setDraft] = useState<AuditLogFilters>(emptyAuditLogFilters)
  const [query, setQuery] = useState({
    filters: emptyAuditLogFilters,
    page: 1,
  })
  const [state, setState] = useState<LoadState>({ status: 'loading' })
  const [users, setUsers] = useState<User[]>([])
  const [filterError, setFilterError] = useState<string | null>(null)

  // The user list only fills the filter; the log is still usable without it.
  useEffect(() => {
    let active = true
    authorizedRequest(usersApi.list)
      .then((response) => {
        if (active) setUsers(response.users)
      })
      .catch(() => {})
    return () => {
      active = false
    }
  }, [authorizedRequest])

  useEffect(() => {
    let active = true
    authorizedRequest((token) => auditLogsApi.list(token, query.filters, query.page))
      .then((response) => {
        if (active) setState({ status: 'ready', page: response })
      })
      .catch((error: unknown) => {
        if (!active) return
        setState({
          status: 'error',
          message: error instanceof ApiError ? error.message : 'Zapisnik aktivnosti nije moguće učitati.',
        })
      })
    return () => {
      active = false
    }
  }, [authorizedRequest, query])

  function load(filters: AuditLogFilters, page = 1) {
    setState({ status: 'loading' })
    setQuery({ filters, page })
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (draft.fromDate && draft.toDate && draft.toDate < draft.fromDate) {
      setFilterError('Datum „Do” ne može biti prije datuma „Od”.')
      return
    }
    setFilterError(null)
    load(draft)
  }

  function handleReset() {
    setFilterError(null)
    setDraft(emptyAuditLogFilters)
    load(emptyAuditLogFilters)
  }

  function showUser(userId: string) {
    const filters = { ...emptyAuditLogFilters, userId }
    setFilterError(null)
    setDraft(filters)
    load(filters)
  }

  const hasFilters = isFiltered(query.filters)

  return (
    <>
      <Header />
      <main className="w1080">
        <div className="head">
          <h1>Zapisnik aktivnosti</h1>
          <p className="muted">
            Tko je što i kada napravio u sustavu: prijave, promjene uloga, izmjene profila i nove ankete. Zapisi se ne
            mogu mijenjati ni brisati.
          </p>
        </div>

        <form className="card" onSubmit={handleSubmit} aria-labelledby="audit-filters-title">
          <h2 id="audit-filters-title">Filtri</h2>
          <div className="grid4">
            <div className="col">
              <label className="lbl" htmlFor="audit-user">
                Korisnik
              </label>
              <select
                id="audit-user"
                className="inp"
                value={draft.userId}
                onChange={(event) => setDraft({ ...draft, userId: event.target.value })}
              >
                <option value="">Svi korisnici</option>
                {users.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.firstName} {u.lastName} ({u.email})
                  </option>
                ))}
              </select>
            </div>
            <div className="col">
              <label className="lbl" htmlFor="audit-action">
                Aktivnost
              </label>
              <select
                id="audit-action"
                className="inp"
                value={draft.action}
                onChange={(event) =>
                  setDraft({
                    ...draft,
                    action: event.target.value as AuditAction | '',
                  })
                }
              >
                <option value="">Sve aktivnosti</option>
                {auditActionGroups.map((group) => (
                  <optgroup key={group.label} label={group.label}>
                    {group.actions.map((action) => (
                      <option key={action} value={action}>
                        {auditActions[action].label}
                      </option>
                    ))}
                  </optgroup>
                ))}
              </select>
            </div>
            <div className="col">
              <label className="lbl" htmlFor="audit-from">
                Od
              </label>
              <input
                id="audit-from"
                type="date"
                className="inp"
                value={draft.fromDate}
                onChange={(event) => setDraft({ ...draft, fromDate: event.target.value })}
              />
            </div>
            <div className="col">
              <label className="lbl" htmlFor="audit-to">
                Do
              </label>
              <input
                id="audit-to"
                type="date"
                className={filterError ? 'inp bad' : 'inp'}
                aria-invalid={filterError ? true : undefined}
                aria-describedby={filterError ? 'audit-to-error' : undefined}
                value={draft.toDate}
                onChange={(event) => setDraft({ ...draft, toDate: event.target.value })}
              />
            </div>
          </div>
          {filterError && (
            <p id="audit-to-error" className="errt">
              {filterError}
            </p>
          )}
          <div className="row-actions">
            <button type="submit" className="btn btn-p btn-sm">
              Primijeni filtre
            </button>
            <button
              type="button"
              className="btn btn-sm"
              onClick={handleReset}
              disabled={!hasFilters && !isFiltered(draft)}
            >
              Poništi
            </button>
          </div>
        </form>

        {state.status === 'loading' && (
          <p className="muted" aria-busy="true">
            Učitavanje aktivnosti…
          </p>
        )}
        {state.status === 'error' && <Alert kind="error">{state.message}</Alert>}
        {state.status === 'ready' && (
          <AuditLogResults
            page={state.page}
            filtered={hasFilters}
            onPageChange={(page) => load(query.filters, page)}
            onShowUser={showUser}
          />
        )}
      </main>
    </>
  )
}

function isFiltered(filters: AuditLogFilters): boolean {
  return Object.values(filters).some(Boolean)
}

interface AuditLogResultsProps {
  page: AuditLogPage
  filtered: boolean
  onPageChange: (page: number) => void
  onShowUser: (userId: string) => void
}

function AuditLogResults({ page, filtered, onPageChange, onShowUser }: AuditLogResultsProps) {
  const first = (page.page - 1) * page.pageSize + 1
  const last = first + page.items.length - 1
  const pageCount = Math.max(1, Math.ceil(page.totalCount / auditLogPageSize))

  return (
    <section className="card" aria-labelledby="audit-results-title">
      <h2 id="audit-results-title">Aktivnosti ({page.totalCount})</h2>

      {page.items.length === 0 ? (
        <p className="muted">
          {filtered ? 'Nema aktivnosti koje odgovaraju odabranim filtrima.' : 'Još nema zabilježenih aktivnosti.'}
        </p>
      ) : (
        <div className="tbl-wrap">
          <table className="tbl audit-tbl">
            <thead>
              <tr>
                <th scope="col">Vrijeme</th>
                <th scope="col">Korisnik</th>
                <th scope="col">Aktivnost</th>
                <th scope="col">Opis</th>
              </tr>
            </thead>
            <tbody>
              {page.items.map((entry) => {
                const action = auditActions[entry.action] ?? {
                  label: entry.action,
                  tone: 'neutral',
                }
                return (
                  <tr key={entry.id}>
                    <td className="nowrap">
                      <time dateTime={entry.occurredAt}>{formatOccurredAt(entry.occurredAt)}</time>
                    </td>
                    <td>
                      {entry.actorId ? (
                        <button
                          type="button"
                          className="link-btn"
                          title="Prikaži samo aktivnosti ovog korisnika"
                          onClick={() => onShowUser(entry.actorId!)}
                        >
                          {entry.actorName}
                        </button>
                      ) : (
                        <span>{entry.actorName}</span>
                      )}
                      {entry.actorEmail && <div className="sm muted">{entry.actorEmail}</div>}
                    </td>
                    <td>
                      <span className={`badge badge-${action.tone}`}>{action.label}</span>
                    </td>
                    <td>
                      {entry.description}
                      {/* A survey's title is already in its description, so only affected users are named here. */}
                      {entry.targetName && !entry.action.startsWith('Survey') && (
                        <div className="sm muted">
                          Odnosi se na:{' '}
                          {entry.targetId ? (
                            <button
                              type="button"
                              className="link-btn"
                              title="Prikaži samo aktivnosti ovog korisnika"
                              onClick={() => onShowUser(entry.targetId!)}
                            >
                              {entry.targetName}
                            </button>
                          ) : (
                            entry.targetName
                          )}
                        </div>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {page.totalCount > 0 && (
        <nav className="pager" aria-label="Stranice zapisnika">
          <span className="sm muted">
            Prikazano {first}–{last} od {page.totalCount}
          </span>
          <div className="row-actions">
            <button
              type="button"
              className="btn btn-sm"
              disabled={page.page <= 1}
              onClick={() => onPageChange(page.page - 1)}
            >
              Prethodna
            </button>
            <span className="sm muted">
              Stranica {page.page} / {pageCount}
            </span>
            <button
              type="button"
              className="btn btn-sm"
              disabled={page.page >= pageCount}
              onClick={() => onPageChange(page.page + 1)}
            >
              Sljedeća
            </button>
          </div>
        </nav>
      )}
    </section>
  )
}
