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
  /**
   * Calls the API with the current access token; on 401 refreshes the tokens once and retries.
   * If the session cannot be renewed, it ends (ProtectedRoute redirects to /login).
   */
  authorizedRequest: <T>(call: (accessToken: string) => Promise<T>) => Promise<T>
  /** Replaces the signed-in user after the profile was changed. */
  updateUser: (user: User) => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
