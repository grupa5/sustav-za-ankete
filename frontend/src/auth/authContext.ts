import { createContext } from 'react'
import type { User } from '../api/users'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

export interface AuthContextValue {
  status: AuthStatus
  user: User | null
  permissions: string[]
  /** True right after the user logged out (until the next login). */
  signedOut: boolean
  /** Throws ApiError when the API rejects the credentials. */
  login: (email: string, password: string) => Promise<void>
  /** Always ends the local session, even if the API call fails; ProtectedRoute then redirects to /login. */
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)
