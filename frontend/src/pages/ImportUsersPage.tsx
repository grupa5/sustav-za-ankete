import { useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { roleLabels, usersApi, type ImportUsersResponse } from '../api/users'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { Header } from '../components/Header'

const exampleCsv = `email;ime;prezime;jmbag;uloga
ana.anic@algebra.hr;Ana;Anić;0036512345;Student
ivo.ivic@algebra.hr;Ivo;Ivić;0036512346;Organizator`

function readFileText(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(typeof reader.result === 'string' ? reader.result : '')
    reader.onerror = () => reject(reader.error)
    reader.readAsText(file)
  })
}

export function ImportUsersPage() {
  const { authorizedRequest } = useAuth()
  const [file, setFile] = useState<File | null>(null)
  const [importing, setImporting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [report, setReport] = useState<ImportUsersResponse | null>(null)

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    setFile(event.target.files?.[0] ?? null)
    setError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!file) {
      setError('Odaberite CSV datoteku.')
      return
    }

    setError(null)
    setReport(null)
    setImporting(true)
    try {
      const content = await readFileText(file)
      if (content.trim() === '') {
        setError('Datoteka je prazna.')
        return
      }
      setReport(await authorizedRequest((token) => usersApi.importUsers(token, content)))
    } catch (caught) {
      if (!(caught instanceof ApiError)) throw caught
      setError(caught.fieldErrors.content?.[0] ?? caught.message)
    } finally {
      setImporting(false)
    }
  }

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>Uvoz korisnika</h1>
          <p className="muted">Dodajte više korisnika odjednom iz CSV datoteke.</p>
        </div>

        <section className="card" aria-labelledby="import-format-title">
          <h2 id="import-format-title">Format datoteke</h2>
          <p className="sm muted">
            Prvi redak sadrži nazive stupaca: email, ime, prezime, jmbag, uloga. Uloga je Student, Organizator ili
            Administrator. JMBAG je obavezan za studente i organizatore. Stupci se mogu odvojiti zarezom ili točkom sa
            zarezom.
          </p>
          <pre className="sm">{exampleCsv}</pre>
        </section>

        <section className="card" aria-labelledby="import-file-title">
          <h2 id="import-file-title">Datoteka</h2>
          <form className="col gap16" onSubmit={handleSubmit} noValidate>
            {error && <Alert kind="error">{error}</Alert>}
            <div className="col">
              <label className="lbl" htmlFor="import-file">
                CSV datoteka
              </label>
              <input id="import-file" type="file" accept=".csv,text/csv" onChange={handleFileChange} />
            </div>
            <div>
              <button type="submit" className="btn btn-p" disabled={importing}>
                {importing ? 'Uvoz…' : 'Uvezi korisnike'}
              </button>
            </div>
          </form>
        </section>

        {report && (
          <>
            <Alert kind="info">
              Uvezeno korisnika: {report.importedCount}. Odbijeno redaka: {report.rejectedCount}.
            </Alert>

            {report.imported.length > 0 && (
              <section className="card" aria-labelledby="imported-title">
                <h2 id="imported-title">Uvezeni korisnici ({report.importedCount})</h2>
                <p className="sm muted">
                  Privremene lozinke prikazuju se samo sada. Proslijedite ih korisnicima prije nego napustite stranicu.
                </p>
                <div className="tbl-wrap">
                  <table className="tbl">
                    <thead>
                      <tr>
                        <th scope="col">Redak</th>
                        <th scope="col">Ime i prezime</th>
                        <th scope="col">Email</th>
                        <th scope="col">Korisničko ime</th>
                        <th scope="col">Uloga</th>
                        <th scope="col">Privremena lozinka</th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.imported.map((user) => (
                        <tr key={user.id}>
                          <td>{user.line}</td>
                          <td>
                            {user.firstName} {user.lastName}
                          </td>
                          <td>{user.email}</td>
                          <td>{user.username}</td>
                          <td>{roleLabels[user.role] ?? user.role}</td>
                          <td>
                            <code>{user.temporaryPassword}</code>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </section>
            )}

            {report.rejected.length > 0 && (
              <section className="card" aria-labelledby="rejected-title">
                <h2 id="rejected-title">Odbijeni redovi ({report.rejectedCount})</h2>
                <div className="tbl-wrap">
                  <table className="tbl">
                    <thead>
                      <tr>
                        <th scope="col">Redak</th>
                        <th scope="col">Email</th>
                        <th scope="col">Razlog</th>
                      </tr>
                    </thead>
                    <tbody>
                      {report.rejected.map((row) => (
                        <tr key={row.line}>
                          <td>{row.line}</td>
                          <td>{row.email || '–'}</td>
                          <td>{row.reason}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </section>
            )}
          </>
        )}
      </main>
    </>
  )
}
