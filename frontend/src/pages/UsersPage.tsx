import { useEffect, useState, type ChangeEvent } from 'react'
import { ApiError } from '../api/client'
import { allRoles, roleLabels, usersApi, type User, type UserRole } from '../api/users'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { Header } from '../components/Header'

type LoadState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; users: User[] }

type Notice = { kind: 'info' | 'error'; message: string }

export function UsersPage() {
  const { user: currentUser, authorizedRequest } = useAuth()
  const [state, setState] = useState<LoadState>({ status: 'loading' })
  const [savingId, setSavingId] = useState<string | null>(null)
  const [notice, setNotice] = useState<Notice | null>(null)

  useEffect(() => {
    let active = true
    authorizedRequest(usersApi.list)
      .then((response) => {
        if (active) setState({ status: 'ready', users: response.users })
      })
      .catch((error: unknown) => {
        if (!active) return
        setState({
          status: 'error',
          message: error instanceof ApiError ? error.message : 'Popis korisnika nije moguće učitati.',
        })
      })
    return () => {
      active = false
    }
  }, [authorizedRequest])

  async function handleRoleChange(target: User, event: ChangeEvent<HTMLSelectElement>) {
    const role = event.target.value as UserRole
    if (role === target.role) return

    setNotice(null)
    setSavingId(target.id)
    try {
      const updated = await authorizedRequest((token) => usersApi.changeRole(token, target.id, role))
      setState((current) =>
        current.status === 'ready'
          ? { ...current, users: current.users.map((u) => (u.id === updated.id ? updated : u)) }
          : current,
      )
      setNotice({
        kind: 'info',
        message: `${updated.firstName} ${updated.lastName} sada ima ulogu: ${roleLabels[updated.role]}. Promjena vrijedi nakon što se korisnik ponovno prijavi ili osvježi stranicu.`,
      })
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      setNotice({ kind: 'error', message: error.message })
    } finally {
      setSavingId(null)
    }
  }

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>Korisnici i uloge</h1>
          <p className="muted">Dodijelite korisnicima ulogu studenta, člana studentske udruge ili administratora.</p>
        </div>

        {notice && <Alert kind={notice.kind}>{notice.message}</Alert>}

        {state.status === 'loading' && (
          <p className="muted" aria-busy="true">
            Učitavanje korisnika…
          </p>
        )}
        {state.status === 'error' && <Alert kind="error">{state.message}</Alert>}

        {state.status === 'ready' && (
          <section className="card" aria-labelledby="users-title">
            <h2 id="users-title">Svi korisnici ({state.users.length})</h2>
            <div className="tbl-wrap">
              <table className="tbl">
                <thead>
                  <tr>
                    <th scope="col">Ime i prezime</th>
                    <th scope="col">Email</th>
                    <th scope="col">JMBAG</th>
                    <th scope="col">Uloga</th>
                  </tr>
                </thead>
                <tbody>
                  {state.users.map((u) => {
                    const isSelf = u.id === currentUser?.id
                    const name = `${u.firstName} ${u.lastName}`
                    return (
                      <tr key={u.id}>
                        <td>
                          {name}
                          {isSelf && <span className="sm muted"> (vi)</span>}
                          {!u.isActive && <span className="sm muted"> · deaktiviran</span>}
                        </td>
                        <td>{u.email}</td>
                        <td>{u.jmbag ?? '–'}</td>
                        <td>
                          <select
                            className="inp"
                            aria-label={`Uloga za ${name}`}
                            value={u.role}
                            disabled={isSelf || savingId !== null}
                            title={isSelf ? 'Ne možete promijeniti vlastitu ulogu.' : undefined}
                            onChange={(event) => handleRoleChange(u, event)}
                          >
                            {allRoles.map((role) => (
                              // Users without a JMBAG (seeded admins) can only be administrators.
                              <option key={role} value={role} disabled={role !== 'Admin' && !u.jmbag}>
                                {roleLabels[role]}
                              </option>
                            ))}
                          </select>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </section>
        )}
      </main>
    </>
  )
}
