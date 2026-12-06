import { Link } from 'react-router-dom'
import { roleLabels } from '../api/users'
import { useAuth } from '../auth/useAuth'
import { Header } from '../components/Header'

export function HomePage() {
  const { user } = useAuth()
  if (!user) return null

  return (
    <>
      <Header />
      <main className="w880">
        <div className="head">
          <h1>Dobrodošli, {user.firstName}!</h1>
          <p className="muted">
            Prijavljeni ste kao {user.firstName} {user.lastName} ({roleLabels[user.role] ?? user.role}).
          </p>
        </div>
        <section className="card" aria-labelledby="profile-title">
          <h2 id="profile-title">Vaš račun</h2>
          <dl className="dl">
            <div>
              <dt>Email</dt>
              <dd>{user.email}</dd>
            </div>
            <div>
              <dt>Korisničko ime</dt>
              <dd>{user.username}</dd>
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
          <p className="sm">
            <Link to="/profile">Uredi osobne podatke</Link>
          </p>
        </section>
        <p className="sm muted">Ankete stižu u sljedećem sprintu.</p>
      </main>
    </>
  )
}
