import type { ReactNode } from 'react'

interface AlertProps {
  kind: 'error' | 'info'
  children: ReactNode
}

export function Alert({ kind, children }: AlertProps) {
  return (
    <div className={kind === 'error' ? 'err' : 'info'} role={kind === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}
