import type { ReactNode } from 'react'

interface AuthLayoutProps {
  title: string
  subtitle?: string
  children: ReactNode
  footer?: ReactNode
}

/** Centered card used by the login and registration pages. */
export function AuthLayout({ title, subtitle, children, footer }: AuthLayoutProps) {
  return (
    <>
      <header className="hdr">
        <span className="logo">e-Glasanje</span>
      </header>
      <main className="w480">
        <div className="head">
          <h1>{title}</h1>
          {subtitle && <p className="muted">{subtitle}</p>}
        </div>
        <div className="card">{children}</div>
        {footer && <p className="sm muted center-text">{footer}</p>}
      </main>
    </>
  )
}
