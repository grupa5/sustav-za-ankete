import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { authApi, type TokenResponse } from '../api/auth'
import { ApiError } from '../api/client'
import { usersApi, type CurrentUserResponse, type User } from '../api/users'
import { AuthContext, type AuthContextValue, type AuthStatus } from './authContext'
import { tokenStorage } from './tokenStorage'

interface AuthState {
  status: AuthStatus
  user: User | null
  permissions: string[]
}

const anonymous: AuthState = { status: 'anonymous', user: null, permissions: [] }

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>(() =>
    tokenStorage.read() ? { status: 'loading', user: null, permissions: [] } : anonymous,
  )

  // True right after the user logged out themselves (the login page shows a notice).
  const [signedOut, setSignedOut] = useState(false)

  // A refresh token can be used only once (the API rotates it and treats reuse as theft),
  // so concurrent refreshes must share one request.
  const refreshInFlight = useRef<Promise<TokenResponse> | null>(null)

  const refreshTokens = useCallback((refreshToken: string) => {
    refreshInFlight.current ??= authApi.refresh(refreshToken).finally(() => {
      refreshInFlight.current = null
    })
    return refreshInFlight.current
  }, [])

  const endSession = useCallback(() => {
    tokenStorage.clear()
    setState(anonymous)
  }, [])

  // Loads /api/users/me; if the access token has expired, refreshes it once and retries.
  const loadCurrentUser = useCallback(async (): Promise<CurrentUserResponse> => {
    const tokens = tokenStorage.read()
    if (!tokens) throw new ApiError(401, 'Niste prijavljeni.')

    try {
      return await usersApi.me(tokens.accessToken)
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401) throw error
    }

    const refreshed = await refreshTokens(tokens.refreshToken)
    tokenStorage.save({ accessToken: refreshed.accessToken, refreshToken: refreshed.refreshToken })
    return usersApi.me(refreshed.accessToken)
  }, [refreshTokens])

  const startedRestore = useRef(false)

  useEffect(() => {
    if (startedRestore.current || state.status !== 'loading') return
    startedRestore.current = true

    loadCurrentUser()
      .then((me) => setState({ status: 'authenticated', user: me.user, permissions: me.permissions }))
      .catch(endSession)
  }, [state.status, loadCurrentUser, endSession])

  const login = useCallback(
    async (email: string, password: string) => {
      const tokens = await authApi.login(email.trim(), password)
      tokenStorage.save({ accessToken: tokens.accessToken, refreshToken: tokens.refreshToken })

      try {
        const me = await loadCurrentUser()
        setState({ status: 'authenticated', user: me.user, permissions: me.permissions })
      } catch (error) {
        endSession()
        throw error
      }
    },
    [loadCurrentUser, endSession],
  )

  const logout = useCallback(async () => {
    const tokens = tokenStorage.read()
    try {
      if (tokens) await authApi.logout(tokens.refreshToken)
    } catch {
      // The local session ends anyway; the server-side session expires on its own.
    } finally {
      // ProtectedRoute now redirects to the login page, which shows the "logged out" notice.
      endSession()
      setSignedOut(true)
    }
  }, [endSession])

  const value = useMemo<AuthContextValue>(
    () => ({ ...state, signedOut: signedOut && state.status === 'anonymous', login, logout }),
    [state, signedOut, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
