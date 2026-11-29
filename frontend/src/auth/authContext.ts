import { createContext } from 'react'
import type { User } from '../api/users'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

export interface AuthContextValue {
  status: AuthStatus
  user: User | null
  permissions: string[]
  /** Throws ApiError when the API rejects the credentials. */
  login: (email: string, password: string) => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)
