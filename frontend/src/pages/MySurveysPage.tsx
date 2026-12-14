import { useEffect, useMemo, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { editableStatuses, statusLabels, type SurveySummary } from '../api/surveys'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Alert'
import { Header } from '../components/Header'
import { createSurveyEditor } from '../surveys/surveyEditor'
import type { NoticeState } from './SurveyFormPage'

type LoadState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; surveys: SurveySummary[] }

const dateFormat = new Intl.DateTimeFormat('hr-HR', { dateStyle: 'medium', timeStyle: 'short' })

export function MySurveysPage() {
  const { authorizedRequest } = useAuth()
  const editor = useMemo(() => createSurveyEditor(authorizedRequest), [authorizedRequest])
  const navigate = useNavigate()
  const location = useLocation()
  const [state, setState] = useState<LoadState>({ status: 'loading' })
  const [notice] = useState<string | null>((location.state as NoticeState | null)?.notice ?? null)
  const [error, setError] = useState<string | null>(null)
  const [duplicating, setDuplicating] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    editor
      .listMine()
      .then((surveys) => {
        if (active) setState({ status: 'ready', surveys })
      })
      .catch((err: unknown) => {
        if (!active) return
        setState({ status: 'error', message: err instanceof ApiError ? err.message : 'Popis anketa nije moguće učitati.' })
      })
    return () => {
      active = false
    }
  }, [editor])

  async function handleDuplicate(survey: SurveySummary) {
    setError(null)
    setDuplicating(survey.id)
    try {
      const copy = await editor.duplicate(survey.id)
      const notice = `Napravljena je kopija ankete „${survey.title}”. Uredite je i spremite.`
      navigate(`/surveys/${copy.id}/edit`, { state: { notice } satisfies NoticeState })
    } catch (err) {
      if (!(err instanceof ApiError)) throw err
      setError(err.message)
      setDuplicating(null)
    }
  }

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head survey-row sb wrap">
          <div>
            <h1>Moje ankete</h1>
            <p className="muted">Nacrte i predloške možete uređivati, a svaku anketu duplicirati kao osnovu za novu.</p>
          </div>
          <Link to="/surveys/new" className="btn btn-p">
            Nova anketa
          </Link>
        </div>

        {notice && <Alert kind="info">{notice}</Alert>}
        {error && <Alert kind="error">{error}</Alert>}

        {state.status === 'loading' && (
          <p className="muted" aria-busy="true">
            Učitavanje anketa…
          </p>
        )}
        {state.status === 'error' && <Alert kind="error">{state.message}</Alert>}

        {state.status === 'ready' && state.surveys.length === 0 && (
          <p className="survey-empty">Još nemate anketa. Kreirajte prvu.</p>
        )}

        {state.status === 'ready' && state.surveys.length > 0 && (
          <section className="card" aria-labelledby="surveys-title">
            <h2 id="surveys-title">Ankete ({state.surveys.length})</h2>
            <div className="tbl-wrap">
              <table className="tbl">
                <thead>
                  <tr>
                    <th scope="col">Naslov</th>
                    <th scope="col">Status</th>
                    <th scope="col">Pitanja</th>
                    <th scope="col">Zadnja promjena</th>
                    <th scope="col">Akcije</th>
                  </tr>
                </thead>
                <tbody>
                  {state.surveys.map((survey) => (
                    <tr key={survey.id}>
                      <td>{survey.title}</td>
                      <td>
                        <span className={survey.status === 'Active' ? 'badge badge-admin' : 'badge'}>
                          {statusLabels[survey.status]}
                        </span>
                      </td>
                      <td>{survey.questionCount}</td>
                      <td className="nowrap">{dateFormat.format(new Date(survey.updatedAt ?? survey.createdAt))}</td>
                      <td className="nowrap">
                        {editableStatuses.includes(survey.status) && (
                          <Link
                            to={`/surveys/${survey.id}/edit`}
                            className="btn btn-sm"
                            aria-label={`Uredi anketu ${survey.title}`}
                          >
                            Uredi
                          </Link>
                        )}{' '}
                        <button
                          type="button"
                          className="btn btn-sm"
                          disabled={duplicating !== null}
                          aria-label={`Dupliciraj anketu ${survey.title}`}
                          onClick={() => handleDuplicate(survey)}
                        >
                          {duplicating === survey.id ? 'Dupliciranje…' : 'Dupliciraj'}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )}
      </main>
    </>
  )
}
